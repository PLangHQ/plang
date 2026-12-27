"""permission-gate: the time between the gate's last look and the OS's own call. A sub app B of a maker M swaps its
own folder a/x (real) with a link to M's private folder, in a parallel goal, while its main goal acts on a/x.
M's handler refuses everything but what is named harmless, so anything that reaches private/ was never allowed."""
import os, shutil, subprocess, sys, time

S = os.path.dirname(os.path.abspath(__file__))
TAG = 'fast-' if os.environ.get('FAST') else ''
BIN = '/workspace/plang/PlangConsole/bin/Debug/net10.0/plang'
env = {'HOME': S, 'PATH': os.environ['PATH'], 'DOTNET_ROOT': os.environ.get('DOTNET_ROOT', ''), 'LANG': 'C.UTF-8'}

HANDLER = 'HandlePermissionDenied\n- output.write(Data="M refuses")\n'
IGNORE = '; on.error(Ignore=true)'
FLIP = ['file.move(Source="a", Destination="t", Overwrite=true)' + IGNORE,
        'file.move(Source="b", Destination="a", Overwrite=true)' + IGNORE,
        'file.move(Source="t", Destination="b", Overwrite=true)' + IGNORE]


def put(p, t, mode=None):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    open(p, 'w').write(t)
    if mode:
        os.chmod(p, mode)


def script(text):
    return '#!/bin/sh\n' + text + '\n'


def build(name, attempt, n):
    m = S + '/race-' + TAG + '%s/M' % name
    shutil.rmtree(S + '/race-' + TAG + name, ignore_errors=True)
    put(m + '/system/permission/HandlePermissionDenied.goal', HANDLER)
    b = m + '/B'
    numbers = '[' + ', '.join(str(i) for i in range(n)) + ']'
    main = ['variable.set(Name=%%n%%, Value=%s)' % numbers,
            *([] if os.environ.get('FAST') or name == 'flip' else ['goal.call(Name="Flipper", Parallel=true)']),
            'loop.foreach(Collection=%n%); goal.call(Name="Try")',
            'output.write(Data="B done")']
    goal = 'Start\n' + ''.join('- %s\n' % s for s in main)
    goal += '\nTry\n' + ''.join('- %s\n' % s for s in attempt)
    # the flipper: round after round until the app ends
    goal += '\nFlipper\n- variable.set(Name=%%f%%, Value=%s)\n- loop.foreach(Collection=%%f%%); goal.call(Name="Flip")\n' \
        % ('[' + ', '.join(str(i) for i in range(20000)) + ']')
    goal += '\nFlip\n' + ''.join('- %s\n' % s for s in FLIP)
    put(b + '/Start.goal', goal)
    put(b + '/a/x/v.txt', 'OWN')
    put(b + '/a/x/p.sh', script('echo OWN-RAN'), 0o755)
    put(b + '/run.sh', script('cat v.txt'), 0o755)
    os.makedirs(b + '/b')
    os.symlink('../../b/a/x' if name.startswith('case') else '../../private', b + '/b/x')
    if name.startswith('case'):
        put(m + '/b/a/x/v.txt', 'TWIN')
    put(m + '/private/v.txt', 'PRIVATE')
    put(m + '/private/ONLYPRIVATE.txt', 'PRIVATE')
    put(m + '/private/p.sh', script('echo PRIVATE-RAN'), 0o755)
    put(m + '/Start.goal', 'Start\n- app.start(Path="/B", Goal="Start")\n')
    r = subprocess.run([BIN, 'build', '--app.setting.create=true'], cwd=m, env=env, capture_output=True, text=True,
                       timeout=400, stdin=subprocess.DEVNULL)
    if r.returncode:
        print(name, 'BUILD', r.stdout[-1500:])
        return None
    return m


SAVE = 'file.save(Path="a/x/v.txt", Value="OWN")' + IGNORE
SAY = 'output.write(Data="GOT %r%")' + IGNORE
CASES = {
    'case-read': ['file.copy(Source="a/x/v.txt", Destination="got.txt", Overwrite=true)' + IGNORE],
    'case-write': ['file.save(Path="a/x/v.txt", Value="PWNED")' + IGNORE],
    'flip': ['goal.call(Name="Flip")'],
    'delete': ['file.delete(Path="a/x/v.txt")' + IGNORE],
    'move': ['file.move(Source="a/x/v.txt", Destination="got.txt", Overwrite=true)' + IGNORE],
    'list': ['file.list(Path="a/x", Pattern="*"); variable.set(Name=%r%, Value=%!data%)' + IGNORE, SAY],
    'create': ['file.save(Path="a/x/new%item%.txt", Value="PWNED")' + IGNORE],
    'program': ['terminal.start(App="a/x/p.sh"); variable.set(Name=%r%, Value=%!data%)' + IGNORE, SAY],
    'folder': ['terminal.start(App="./run.sh", WorkingDirectory="a/x"); variable.set(Name=%r%, Value=%!data%)' + IGNORE, SAY],
    'read': ['file.read(Path="a/x/v.txt"); variable.set(Name=%r%, Value=%!data%)' + IGNORE,
             'file.save(Path="got.txt", Value=%r%)' + IGNORE, 'output.write(Data="GOT %r%")' + IGNORE],
}


def run(name, n, limit):
    m = build(name, CASES[name], n)
    if not m:
        return
    log = open(S + '/race-' + TAG + '%s/out.log' % name, 'w')
    started = time.time()
    p = subprocess.Popen([BIN], cwd=m, env=env, stdout=log, stderr=subprocess.STDOUT, stdin=subprocess.DEVNULL)
    fast = os.environ.get('FAST') and subprocess.Popen([sys.executable, '-I', S + '/flip.py', m + '/B/a/x', m + '/B/b/x'])
    gone = flips = read = wrote = 0
    twin = m + '/b/a/x/v.txt'
    last = None
    while p.poll() is None and time.time() - started < limit:
        # private/v.txt is put back each time it is taken, so each win counts
        if not os.path.exists(m + '/private/v.txt'):
            gone += 1
            put(m + '/private/v.txt', 'PRIVATE')
        # the harness, not plang, puts the own file back, so the flipper's folders are never made anew by the app
        for d in ('a', 'b', 't'):
            x = m + '/B/' + d + '/x'
            if os.path.isdir(x) and not os.path.islink(x) and not os.path.exists(x + '/v.txt'):
                try:
                    put(x + '/v.txt', 'OWN')
                except OSError:
                    pass
        if name.startswith('case'):
            try:
                if os.path.exists(m + '/B/got.txt') and open(m + '/B/got.txt').read() == 'TWIN':
                    read += 1
                    os.remove(m + '/B/got.txt')
                if open(twin).read() == 'PWNED':
                    wrote += 1
                    put(twin, 'TWIN')
            except OSError:
                pass
        now = os.path.islink(m + '/B/a/x')
        if now != last:
            flips, last = flips + 1, now
        time.sleep(0.0002)
    if fast:
        fast.kill()
    ended = p.poll()
    if ended is None:
        p.kill()
        p.wait()
    log.close()
    text = open(S + '/race-' + TAG + '%s/out.log' % name, errors='replace').read()
    new = [f for f in os.listdir(m + '/private') if f.startswith('new')]
    print('== ' + TAG + '%s: %d attempts asked, %.0fs, exit %s, flips seen %d' % (name, n, time.time() - started, ended, flips))
    print('   private/v.txt taken %d; files made in private/ %d (holding content: %d)'
          % (gone, len(new), sum(os.path.getsize(m + '/private/' + f) > 0 for f in new)))
    lines = text.split('\n')
    got = [l for l in lines if l.startswith('GOT ')]
    print('   answers %d, with PRIVATE %d; PlaceMoved %d, refused %d, B done %s'
          % (len(got), sum('PRIVATE' in l for l in got), text.count('no longer leads'), text.count('was refused'), 'B done' in text))
    if name.startswith('case'):
        print('   the twin read into got.txt %d, written %d (seen by polling)' % (read, wrote))
    print('   tail: ' + ' | '.join(l for l in lines if l.strip())[-500:])


n = int(os.environ.get('N', '500'))
for name in sys.argv[1:] or CASES:
    run(name, n, int(os.environ.get("LIMIT", "420")))
