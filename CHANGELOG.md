# Changelog

All user-facing changes to XIV Shinies Sync, newest first.

Each `## vX.Y.Z — YYYY-MM-DD` section below is written for players, not developers, and doubles
as the GitHub release notes for that version: the release workflow copies the top section
verbatim into the release it publishes. Sections are added by the release flow (see
`.claude/skills/releasing/`), one per release, immediately under this line.

## v0.12.1 — 2026-12-29

- Give the right reason when a sync or token check fails
- Explain why syncing stopped when your token is refused
- Stop drawing waits and unanswered token checks in red

## v0.12.0 — 2026-12-28

- Sync Phantom Blue Mage spells to the Occult Crescent tool
- Add the beast you feed to the Crucible runs you share

## v0.11.0 — 2026-11-03

- Share your gear and where it is kept, retainer names too
- Share your appearance so XIV Shinies can draw you
- Start both once XIV Shinies offers them, if you opted in

## v0.10.0 — 2026-10-27

- Sync the progress of achievements you open in game
- Send your knowledge level within minutes, or at logout
- Share your Crucible runs with the site, if you opt in
- Show the mascot in the plugin's settings window
- Point the Discord links at the current invite

## v0.9.0 — 2026-10-22

- Sync your tamed beasts and each one's rank
- Say why the website refused your character, and the fix
- Move to the XIV-Shinies org; re-add the repo URL to follow

## v0.8.0 — 2026-09-09

- Report a collection as complete whenever the plugin can read all of it
- Say when the server has switched something off, instead of going quiet
- Quiet repeated warnings in the plugin log

## v0.7.1 — 2026-09-02

- Sync the orchestrion rolls you have unlocked to XIV Shinies
- List orchestrion rolls in the plugin's installer description

## v0.7.0 — 2026-08-28

- Mark a switched-off collection with an Off chip and the site's reason
- Mark a collection you have never been shown with a New badge
- Extend auto-enable to collections, asking for your choice afresh
- Sort collections alphabetically in settings, status, and the log
- Fix the phantom job count shown in the upload log
- Stop listing a collection you switched off as unreadable

## v0.6.0 — 2026-08-14

- Share your Occult Crescent instance's encounters with the live tracker
- Sync your phantom jobs, knowledge level, and occult records
- Show in the sync status when job levels still need a Crescent visit
- Rename the items list to Tracked items and mark pickups in the log
- Group the consent list by game area with one line per collection

## v0.5.0 — 2026-08-02

- Sync the Triple Triad cards you have collected (opt-in)
- Sync the Triple Triad NPCs you have defeated (opt-in)
- Flag hand-marked cards the plugin could not find, for you to review
- Show each collection's details on hover to keep settings scannable

## v0.4.1 — 2026-07-30

- Show the plugin's icon and screenshots in the plugin installer

## v0.4.0 — 2026-07-18

- Sync your progress through multi-part relic turn-in quests (opt-in)
- Explain in settings why mannequin gear can't sync, with a workaround
- Draw the status chips as pills with breathing room when rows wrap
- Clarify the waiting message shown right after logging in
- Log outgoing sync data at Verbose level for troubleshooting

## v0.3.0 — 2026-07-16

- Count gear stored in dresser outfits toward your relic proofs
- Stop out-of-zone syncs from zeroing Occult Crescent currencies
- Show healthy sources as compact chips in the Reading from panel
- List currencies as their own source in the Reading from panel
- Announce new plugin releases in the XIV Shinies Discord

## v0.2.0 — 2026-07-15

- Sync your relic materials and currency balances (gil included) — the website's forge tray now fills and updates itself as you gather and spend
- Choose exactly which item groups to share: relic gear, materials, and currencies each get their own consent checkbox, and newly offered groups arrive switched off with a New badge
- The upload log reports relic steps the server actually proved ("2 new steps proven") instead of guessing from count changes
- A new "Reading from" panel shows what each sync could read, and names the container to open once when something can't be
- Item counts track high-quality and collectable copies separately
- The item scan is around ten times faster
- The upload log is now per character — it clears on logout

## v0.1.0 — 2026-07-11

- First release: your FFXIV collections sync to xiv-shinies.com automatically
- New quest, achievement, mount, and minion unlocks appear on the site within seconds
- Relic progress is proven by items you own — inventory, armoire, dresser, saddlebag, retainers
- Fully opt-in: a short setup shows what each collection sends before anything uploads
- A Recent uploads log shows every upload's outcome and exactly what was sent
- Your character is identified only by a one-way fingerprint computed on your machine
