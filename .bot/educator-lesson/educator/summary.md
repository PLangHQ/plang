# Educator — summary

**Version:** v5

## What this is
Ingi asked (through the plang-me and peer bots, 2026-11-03) for in-app help on every admin page of two customer projects:
- **Hópkaup**: a live tour in Icelandic. It drives the real UI while Puck speaks, one short audio "bút" per sentence.
- **Heilsumynd**: step lessons in English in the "?" slider. Each step is a cropped screenshot with a highlight and voice.

Both projects are confidential. Only script text goes to Google TTS, and the images use only fake data.

## What was done
- **Hópkaup** (`/shared/hopkaup/hjalp/`, scripts in `tools/kaflar.js`, then `node tools/smida.js` and `python3 tools/tal.py <mappa>`):
  - Audio is finished for all CRM chapters.
  - New CRM chapters 07 póstsamskipti, 09 tilboð, 10 tilboð sem renna út and 15 tvítekningar, written from the hopkaup bot's descriptions.
  - New product chapters vorur-01-skra, vorur-02-breyta and vorur-03-texti. They use the sample page `opna: vara-synishorn`.
  - Every kafli.json now carries `sida`.
  - Chapters 08 and 13 stay off prod until mail sending is connected.
- **Heilsumynd** (`/shared/educator/animations/heilsumynd-admin/`):
  - New lessons 3-calendar to 14-ai-usage, built from the bot's screenshots and notes. Each was built from 2-tests as template and checked in Chromium at 420 px.
  - 3-calendar is voiced and in the Heilsumynd repo.
  - 4-customers to 15-mottaka (Reception, in Icelandic) are voiced through OpenRouter (Ingi approved; no daily cap) and checked by transcription. Calendar and Customers are on prod. The rest are handed to the Heilsumynd bot to wire up and deploy.
- **Heilsumynd Windows kiosk film** (`/shared/educator/animations/heilsumynd-kiosk-windows/`, 2026-12-04/05):
  - Ingi asked for the story of the kiosk build. The first cut was a 30-scene Icelandic lesson. Ingi called it boring, so it was remade as a 17-scene English marketing film, "From idea to reality": 2:21, voice Fenrir, a WebAudio score, and a clock that runs from 15:10 to 22:30.
  - `index.html` is the player. `tools/tal.py` records the voice, `tools/hlusta.py` checks it by transcription, and `tools/mp4.js` renders the mp4 with sound. The full mp4 and the phone copy (`-simi.mp4`) are in the folder; the phone copy was delivered to Ingi on 2026-12-05.
  - It claims nothing that is not done: ssh is still open and the Windows shell is not replaced. The Icelandic lesson is kept in `is/`.
  - Waiting on Ingi's verdict on the voice and the music.
- **Next:**
  - Once the audio is in, tell the Heilsumynd bot which lessons can deploy.
  - Have someone listen to the flagged words. Hópkaup: bíð svars, Seldu, Á dagskrá, þemadagana. Heilsumynd: the Icelandic labels Puck reads in English text.

## Code example
A Heilsumynd step (in index.html):
```js
{ img: '08.png', hl: [391, 26, 266, 50], tap: true, title: 'Move a booking',
  text: 'To move a booking, call the customer first. Then pick a free slot in Move to, and press Move. ...',
  notes: '05: form in bookingCard.html, posts to /admin/calendar/day/move ...' },
```
A Hópkaup bút (in kaflar.js):
```js
['renn-04', 'Takkarnir +1, +7, +14 og +30 setja næsta samband ...', [{ blikka: 'rennur-ut.naest' }], [spurningar], [ord]],
```
