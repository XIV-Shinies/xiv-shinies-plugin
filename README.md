<div align="center">
  <img src="src/XIVShinies.SyncPlugin/images/icon.png" width="120" alt="The XIV Shinies mascot holding a teal gem">
  <h1>XIV Shinies Sync</h1>
  <p><em>Your collections, on <a href="https://xiv-shinies.com">xiv-shinies.com</a>, as you earn them.</em></p>
  <p>
    <a href="https://xiv-shinies.com">🌐 xiv-shinies.com</a>
    &nbsp;·&nbsp;
    <a href="https://discord.gg/trPRw5KyDt">💬 Discord</a>
    &nbsp;·&nbsp;
    <a href="https://www.patreon.com/c/noranda/">💛 Sponsor</a>
  </p>
</div>

A [Dalamud](https://github.com/goatcorp/Dalamud) plugin for Final Fantasy XIV that
automatically records your collection progress on [XIV Shinies](https://xiv-shinies.com).
New unlocks — quests, achievements, mounts, minions, and more — appear on the site within
seconds, and most of the rest syncs automatically in the background, so you stop hand-marking
what you already earned.

![The settings window: sync status, collection toggles, and the branded header](images/screenshots/settings-1-masthead-sync.png)

## How it works

The plugin reads completion facts directly from your own game client and uploads them over
HTTPS to XIV Shinies, which does all the derivation server-side. A plugin upload is
first-party evidence from inside the game client, so it outranks a Lodestone scrape. It does
not prove ownership: uploads are accepted only for a character you have verified on the site
with the Lodestone bio code. The plugin itself is deliberately a **dumb fact-reader**: it
sends only raw facts the game knows and never computes site concepts like relic steps — which
keeps it stable as the site grows new collections and rules.

**Quests**, **Achievements**, **Mounts**, **Minions** and **Orchestrion rolls** upload within
seconds of the unlock, because the game announces those the moment they happen. Achievements
need your Achievements window opened at least once each session first, since the game loads
that list only then.

Everything else travels with the periodic full sync, or immediately when you press
**Sync now**: **Tracked items** (the item counts that prove relic progress), **Quest
progress**, **Triple Triad cards**, **Triple Triad NPCs**, **Occult records**, **Phantom
Blue Mage spells**, **Gear & glamour storage** and **Character appearance**. **Phantom jobs** are
read by any full sync (login, periodic or Sync now) that runs while you are inside the Occult
Crescent, and your knowledge level once you open the review window at Jeffroy. **Tamed
beasts** upload within
seconds of a change being read, when you talk to the Crucible's NPC or open your Master's
Bestiary. **Achievement progress** and your knowledge level go up with the next sync, or on their
own within five minutes or when you log out; achievement progress is read when you open an
achievement in your Achievements window.

## What gets sent

Only facts about your **own local character** and the instance you are in, and only for what you
switch on (the live Occult tracker starts on; everything else starts off):

- Completed **quest** IDs
- Unlocked **achievement**, **mount**, and **minion** IDs
- **Achievement progress**: the progress the game receives while your Achievements window is
  open, normally for each achievement you open there, and when it arrived. The plugin never asks
  the game for progress itself
- Unlocked **orchestrion roll** IDs — the tunes playable from your orchestrion list, not the
  unused roll items sitting in your bags
- Collected **Triple Triad card** IDs, and the IDs of the game's own **Triple Triad NPCs** you
  have defeated — computer opponents, never other players
- **Possession counts** for the specific relic-stage items XIV Shinies asks about — checked
  across your inventory, armoire, glamour dresser, saddlebag, and retainers
- **Phantom job levels and experience**, read while you are inside the Occult Crescent, and
  your **knowledge level** when you open the review window yourself
- Discovered **occult record** IDs
- Learned **Phantom Blue Mage spell** IDs
- Bestiary numbers of the **beasts you have tamed** as a beastmaster, and **each one's rank**,
  recorded when you talk to the NPC at the Crucible of the Unbroken's entrance. Your Master's
  Bestiary is read when you open it too: it confirms the whole set and adds any beast the NPC's
  record could not (one still at rank 1 with no experience, or every beast if a game update moves
  the record). It shows part of itself at a time and remembers the last filter you set, so page
  through it once with no filter applied. Nothing else about you is read for this beyond the zone
  you are in, and other players are never involved
- The ID numbers and copy counts of the **gear you hold and where it is kept**: your Glamour
  Dresser (with each piece's quality and dyes), outfit glamours, Armoire, and the gear you wear or
  keep in your bags, armoury chest, saddlebag, retainers and retainer market listings, down to
  which retainer holds each piece — plus which of those storage locations could be read, how many
  retainers you have, and their names. A retainer is identified by a one-way hash of its id, never
  the id itself, and its name is read only once you have used a Summoning Bell this session. Gear
  only; materials and other items are never included. Your bags, equipped gear and armoury chest
  are read at login and on every scheduled or manual sync; the dresser, Armoire and saddlebag once
  you have opened and closed each one this session (dresser dyes only in the area where you opened
  it); and your retainers from the game's saved copy of each one you have summoned, which survives
  logging out, plus the market listings of the one summoned most recently. Nothing is read while a
  storage window is open. This is a picture of what you hold right now, so the site can tell when
  a piece has left your storage — though nothing you marked by hand is ever unmarked
- Your **character's appearance** as set in the character creator (race, clan, gender, face, hair,
  eyes, colors and body), the glasses you wear, and your display settings: whether your weapon,
  headgear, visor, Viera ears and Free Company crest are shown — read from your own character, so
  XIV Shinies can draw you as you are
- **Live Occult Crescent instance state**, while you are inside one: which critical
  encounters, FATEs, and Forked Tower windows are up in your instance, and which world you
  are on, powering the site's live occult tracker for that world's region. This is world
  state — nothing about you beyond your presence in the instance, and never anything about
  other players. It starts enabled (the setup wizard shows the ticked box before anything
  sends) and can be switched off any time in the settings. If XIV Shinies has the tracker
  switched off while you are setting up, the wizard cannot offer you that box — so it starts
  **off** instead, and you can turn it on from the settings whenever you like
- **Crucible runs**, if you switch the sharing on (it starts off, and nothing turns it on but
  you): from the beasts you pick at the Crucible of the Unbroken's entrance until you leave a
  board, what the Crucible's windows show between fights (the board, your beasts, bag, tokens,
  treasure, loot, shop offers and results), which beast you pick to feed, your own HP, and the HP of
  each beast you call out (fights included, sent once each fight is over), each stamped with when
  and where it was read or closed, filling in your run on the site. On a board it also checks in
  regularly, fights included, and says when you leave. During a fight the only thing read about
  your run is which beast you have out and its HP, sent once the fight is over: nothing is read
  from the Crucible's windows or your own HP until then, and nothing about damage, actions or the
  battle log is ever read. Enemies are skipped: nothing about them is sent beyond how many your run
  beat and the points they were worth, as the results screen shows them. To tell which beast you
  feed, the plugin notes the row you click in the team window and which button you press on a
  yes/no prompt while that window is open, never what the prompt says. Nothing about other players
  is read or sent

The gear and appearance collections are read only once XIV Shinies offers them; until then
neither is read or sent, and the settings show each as not offered (or, before XIV Shinies has
answered, as waiting for its answer).

For a collection the plugin can read end to end, the upload also declares that the list is
complete. That is what lets the site point out something you marked by hand that the plugin
did not find, so you can review it — nothing is ever unmarked for you.

Your character is identified by a **one-way fingerprint computed on your machine** — the raw
ContentId never leaves the game process, and never lands in logs or config. Your character's
name and home world are sent so the site can match the character you already claimed and
verified there (with the Lodestone bio code). Nothing about other players is ever read or sent.

The exact wire format is documented in [`docs/api-contract.md`](docs/api-contract.md); the
deployed XIV Shinies server is its authority. How each Dalamud rule is satisfied is documented
rule-by-rule in [`docs/dalamud-compliance.md`](docs/dalamud-compliance.md).

## Fully opt-in

Nothing uploads until you finish a short first-run setup that shows exactly what each
collection sends and asks you to switch categories on explicitly. Every category — and syncing
as a whole — can be toggled at any time from the settings window (`/shinies`).

Sharing your Crucible runs is its own switch: it starts off, the offer below never turns it on,
and it is marked **New** in the settings until you have seen it.

Setup also offers to start new collections switched on as soon as the site makes them available to
you, whatever they send, so that if you always opt in you are not asked every time. It is off
unless you tick it, and either way a new collection is marked **New** in the settings until you have
seen it — there you can read what it sends and switch it on or off.

![The first-run wizard: what it sends, and your privacy, before anything uploads](images/screenshots/wizard-1-welcome.png)

## See exactly what was sent

The settings window keeps a **Recent uploads** log: every collection upload's time, trigger,
outcome, and per-category counts, with changes since the previous upload highlighted. The live
Occult tracker and the Crucible run sharing upload too often to list, so each appears only when
an upload is refused and sharing stops until you fix it. **Copy log** puts a plain-text version
on your clipboard for bug reports — it carries counts, outcomes, and failure diagnostics only,
never IDs or character identity. The log lives in memory and clears on logout and when the plugin unloads.

![The Recent uploads log: per-upload counts, outcomes, and change highlights](images/screenshots/settings-5-uploads.png)

## Installing

### From the plugin repository

1. In-game, open `/xlsettings` → **Experimental**.
2. Add this URL under **Custom Plugin Repositories**:

   ```
   https://raw.githubusercontent.com/XIV-Shinies/xiv-shinies-plugin/main/repo.json
   ```

3. Save, then install **XIV Shinies Sync** from `/xlplugins`.

### For development

See [CONTRIBUTING.md](CONTRIBUTING.md) for prerequisites, building, loading the dev plugin
in-game, and the project's testing philosophy.

## Contributing, security, and AI disclosure

- **Contributions** are welcome — read [CONTRIBUTING.md](CONTRIBUTING.md) first; this project
  follows [Dalamud's plugin guidelines](https://dalamud.dev/plugin-publishing/restrictions/)
  strictly, and PRs are reviewed against them.
- **Security issues**: see [SECURITY.md](SECURITY.md) — please report privately.
- **AI involvement** in this codebase is disclosed centrally in
  [AI-DECLARATION.md](AI-DECLARATION.md). The plugin icon and all shipped imagery are
  hand-made.

## License

[MIT](LICENSE) © Noranda
