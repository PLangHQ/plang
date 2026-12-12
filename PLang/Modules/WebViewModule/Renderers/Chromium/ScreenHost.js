// Runs in the screen's page, put there by the runtime. It makes the views (<controlledframe> elements) inside the
// page's own elements and tells the runtime what happens in them. Web content in a view has no way to this script or to
// the __plangHost binding, both exist in the screen's page only.
(() => {
	if (window !== window.top || location.protocol !== 'isolated-app:' || window.__plangViews) return;

	const post = (message) => window.__plangHost(JSON.stringify(message));
	const views = new Map();     // name -> { frame, url, title, partition }
	const pending = new Map();   // id -> { view, allow(text), refuse() }
	let nextId = 0;
	let recording = null;        // the MediaRecorder of the running recording

	Object.defineProperty(window, 'plang', { value: Object.freeze({ send: (data) => post({ type: 'message', data }) }) });

	const find = (name) => {
		const view = views.get(name);
		if (!view) throw new Error(`There is no view named ${name}`);
		return view;
	};

	const state = async (name, view, error) => {
		let canGoBack = false, canGoForward = false;
		try {
			canGoBack = await view.frame.canGoBack();
			canGoForward = await view.frame.canGoForward();
		} catch { /* the view is gone */ }
		return { name, url: view.url, title: view.title, canGoBack, canGoForward, error: error || null };
	};

	const ask = (name, kind, url, text, allow, refuse) => {
		const id = `ask${++nextId}`;
		pending.set(id, { view: name, allow, refuse });
		post({ type: 'ask', request: { id, view: name, kind, url, text } });
	};

	const forget = (name) => {
		const view = views.get(name);
		if (!view) return;
		views.delete(name);
		for (const [id, request] of pending) {
			if (request.view !== name) continue;
			pending.delete(id);
			try { request.refuse(); } catch { /* the view is gone */ }
		}
		view.frame.remove();
		post({ type: 'closed', view: { name, url: view.url, title: view.title, canGoBack: false, canGoForward: false, error: null } });
	};

	// A view whose element the page removed is closed.
	new MutationObserver(() => {
		for (const [name, view] of views) if (!view.frame.isConnected) forget(name);
	}).observe(document, { childList: true, subtree: true });

	const listen = (name, view) => {
		const frame = view.frame;
		const current = () => views.get(name) === view;

		frame.addEventListener('loadcommit', async (e) => {
			if (!e.isTopLevel || !current()) return;
			view.url = e.url;
			post({ type: 'navigated', view: await state(name, view) });
		});
		frame.addEventListener('loadstop', async () => {
			if (!current()) return;
			try {
				const [title] = await frame.executeScript({ code: 'document.title' });
				view.title = title;
			} catch { view.title = null; /* an error page lets no script in */ }
			post({ type: 'loaded', view: await state(name, view) });
		});
		frame.addEventListener('loadabort', async (e) => {
			// Aborted is not a failure: the address turned out to be a download, or another navigation replaced this one.
			if (!e.isTopLevel || !current() || e.reason === 'ERR_ABORTED') return;
			post({ type: 'loaded', view: await state(name, view, e.reason) });
		});
		frame.addEventListener('newwindow', (e) => {
			e.preventDefault();
			const id = `window${++nextId}`, popup = e.window;
			pending.set(id, { view: name, window: popup, partition: view.partition, refuse: () => popup.discard() });
			post({ type: 'window', window: { id, view: name, url: e.targetUrl } });
		});
		frame.addEventListener('permissionrequest', (e) => {
			e.preventDefault();
			const request = e.request;
			ask(name, e.permission, request.url || view.url, null, () => request.allow(), () => request.deny());
		});
		frame.addEventListener('dialog', (e) => {
			e.preventDefault();
			const dialog = e.dialog;
			ask(name, e.messageType, view.url, e.messageText, (text) => dialog.ok(text || ''), () => dialog.cancel());
		});
		frame.addEventListener('close', () => { if (current()) forget(name); });
		frame.addEventListener('exit', (e) => {
			if (current() && e.reason !== 'normal') state(name, view, e.reason).then((v) => post({ type: 'loaded', view: v }));
		});
	};

	window.__plangViews = {
		open({ view: name, element, url, profile, fromWindow }) {
			const host = document.querySelector(element);
			if (!host) throw new Error(`There is no element ${element} on the screen`);

			let popup = null;
			if (fromWindow) {
				popup = pending.get(fromWindow);
				if (!popup || !popup.window) throw new Error('That window is not waiting to be opened');
			}
			forget(name);

			const frame = document.createElement('controlledframe');
			// A window shares the storage of the view that opened it.
			const partition = popup ? popup.partition : profile ? `persist:${profile}` : `private${++nextId}`;
			frame.partition = partition;
			frame.style.cssText = 'display:block;width:100%;height:100%;border:0';
			const view = { frame, url: null, title: null, partition };
			views.set(name, view);
			listen(name, view);
			host.append(frame);

			if (popup) {
				pending.delete(fromWindow);
				popup.window.attach(frame);
			} else if (url) {
				frame.src = url;
			}
		},
		navigate: (name, url) => { find(name).frame.src = url; },
		back: (name) => find(name).frame.back().then(() => {}),
		forward: (name) => find(name).frame.forward().then(() => {}),
		reload: (name) => find(name).frame.reload(),
		stop: (name) => find(name).frame.stop(),
		focus: (name) => find(name).frame.focus(),
		list: () => Promise.all([...views].map(([name, view]) => state(name, view))),
		run: async (name, code) => (await find(name).frame.executeScript({ code }))[0],
		// Where on the page a view or an element is, for a screenshot of only that.
		area(view, element) {
			const target = view ? find(view).frame : document.querySelector(element);
			if (!target) throw new Error(`There is no element ${element} on the screen`);
			const box = target.getBoundingClientRect();
			if (box.width < 1 || box.height < 1) throw new Error(`${view ? `The view ${view}` : element} is not visible on the screen`);
			return { x: box.x, y: box.y, width: box.width, height: box.height, viewport: window.innerWidth };
		},
		answer(id, allow, text) {
			const request = pending.get(id);
			if (!request) return false;
			if (allow && !request.allow) throw new Error('A window is allowed by opening it in a view');
			pending.delete(id);
			if (allow) request.allow(text); else request.refuse();
			return true;
		},
		async clear(name) {
			const frame = find(name).frame;
			await frame.clearData({ since: 0 }, { appcache: true, cache: true, cookies: true, fileSystems: true, indexedDB: true, localStorage: true, persistentCookies: true, sessionCookies: true, webSQL: true });
		},
		close: (name) => forget(name),

		// Records the camera and/or microphone of the machine in the screen's own page. Every `interval` milliseconds the
		// recorded part is sent on as a chunk; the parts in order make the recording (the first has the file's header).
		async startRecording(kind, interval) {
			await window.__plangViews.stopRecording();
			const stream = await navigator.mediaDevices.getUserMedia({ audio: kind !== 'camera', video: kind !== 'microphone' });
			const types = kind === 'microphone'
				? ['audio/webm;codecs=opus', 'audio/webm', 'audio/ogg;codecs=opus']
				: ['video/webm;codecs=vp8,opus', 'video/webm;codecs=vp9,opus', 'video/webm'];
			const mimeType = types.find((t) => MediaRecorder.isTypeSupported(t));
			const recorder = mimeType ? new MediaRecorder(stream, { mimeType }) : new MediaRecorder(stream);
			let index = 0;
			let sending = Promise.resolve();
			recorder.ondataavailable = (e) => {
				if (!e.data || e.data.size === 0) return;
				const chunkIndex = index++;
				// In order, also when a later chunk is read faster than an earlier one.
				sending = sending.then(() => new Promise((resolve) => {
					const reader = new FileReader();
					reader.onloadend = () => {
						// The type in front of the data can hold a comma (codecs=vp8,opus).
						const url = String(reader.result), data = url.slice(url.indexOf(';base64,') + ';base64,'.length);
						post({ type: 'chunk', chunk: { kind, mimeType: recorder.mimeType, index: chunkIndex, data } });
						resolve();
					};
					reader.readAsDataURL(e.data);
				}));
			};
			recorder.onstop = () => {
				stream.getTracks().forEach((t) => t.stop());
				sending.then(() => post({ type: 'recordingEnded', chunk: { kind, mimeType: recorder.mimeType, index, data: '' } }));
			};
			recording = recorder;
			recorder.start(interval);
		},
		async stopRecording() {
			const recorder = recording;
			recording = null;
			if (recorder && recorder.state !== 'inactive') recorder.stop();
		}
	};
})();
