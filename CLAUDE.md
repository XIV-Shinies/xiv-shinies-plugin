# CLAUDE.md — XIV Shinies Sync (Dalamud plugin)

Guidance for working in **this** repo. This is the C# / .NET 10 Dalamud plugin that syncs
in-game collection progress to XIV Shinies. It is a **separate repo** from the main
`xiv-shinies` web app.

## Working style — comments (read first)

Comments ship in a public repo and are read by a contributor seeing the code cold, who knows C#.
Keep them **concise** and **plain**:

- **Comment the why.** State the reason, constraint, or consequence the code cannot show. Don't
  restate what the code does, explain C# syntax, or compare C# to another language.
- **Short by default.** A one-line `<summary>` is the norm, two lines at most. Add `<remarks>`
  only for a constraint a reader needs, three sentences or fewer. Inline comments run one or two
  lines. State each reason once; elsewhere point to it ("see `CollectionStatusMemory`") or give
  it in a clause.
- **Shorten without losing facts.** When trimming a comment, keep every constraint, hazard,
  compliance rule and wire fact it carried, or move it to a home that a pointer reaches.
- **Plain words.** Short sentences, everyday words, no shorthand ("e.g.", "~", "w/").
- **Never explain code by its history**: how it was built or tested ("pure, so it is
  unit-tested"), the class it imitates ("in the `SyncScheduler` mold"), or "for the same reason
  as X". Write the fact itself.

**Comments describe the code as it is — never as it changed.** A comment is read by
someone who has never seen any earlier version, so anything framed against a previous
state is noise to them and rots as soon as the code moves again. This includes version
numbers, release ordering, phase/task references, and — the recurring offender —
*diff narration*: describing a choice in contrast to the thing it replaced. Write the
durable fact instead:

| ❌ Diff narration                                                  | ✅ Durable fact                                                     |
| ------------------------------------------------------------------ | ------------------------------------------------------------------ |
| `// Drawn at the normal text color rather than muted.`             | `// This is the consent disclosure, so it draws at full contrast.` |
| `// At the default scale this is unchanged from before.`           | `// At the default scale this is one TextColored call.`            |
| `// This replaces an earlier design that only read the cache when…`| `// Summing is what lets a total include copies on a retainer.`     |
| `// Now uses HasItem before GetItemCount.`                         | `// GetItemCount's behavior for an untracked id is undocumented.`   |

Rule of thumb: if a sentence only makes sense to someone who saw the diff, delete it.
The exception is a genuine mechanism contrast that is still true today ("painting
through the draw list rather than a second `Text` call, so the layout cursor is not
advanced") — that explains *how the code works now*, not what it used to be.

## What this is

A Dalamud plugin (API level 15, `Dalamud.NET.Sdk/15.0.0`, .NET 10) scaffolded from
goatcorp's SamplePlugin. It reads completion facts from the local game client and uploads
them to the deployed XIV Shinies API. The plugin is a **dumb fact-reader**: it sends only
raw facts the game knows (completed quest IDs, unlocked achievement/mount/minion IDs, owned
item counts) and never computes app concepts like relic steps or derivations — the server
does all derivation. This keeps the plugin stable as the server grows new collections and
rules.

## The API contract is the source of truth

The client-facing wire format — auth, endpoints, payload schema, status codes, character
binding — is documented in [`docs/api-contract.md`](docs/api-contract.md). Work from it when
building or changing any request/response type; never implement payloads/DTOs from memory or
guess field names.

The **deployed XIV Shinies server** defines and enforces the contract and is the ultimate
authority: if the live API and that doc ever disagree, the server wins and the doc must be
corrected. Treat any plugin/server mismatch as a bug in the plugin.

## Layout

```
XIVShinies.SyncPlugin.slnx            solution (.slnx — .NET 10 default format)
src/XIVShinies.SyncPlugin/            the plugin
  XIVShinies.SyncPlugin.csproj        <Project Sdk="Dalamud.NET.Sdk/15.0.0">
  XIVShinies.SyncPlugin.json          plugin manifest (Name, Punchline, Tags, RepoUrl)
  Plugin.cs                           IDalamudPlugin entry point, /shinies command
  Configuration.cs                    IPluginConfiguration (the persisted shell)
  PluginSettings.cs                   the settings and their rules (Dalamud-free, unit-tested)
  PluginMeta.cs                       pure constants/helpers (unit-tested)
  Api/                                HTTP client, request/response DTOs, backend URL rules
  Collectors/                         one ICollector per collection, plus registry, runner, gates
  Sync/                               scheduling, payload assembly and caps, upload log
  Glamour/                            glamour snapshot builder and wire shape (pure)
  Appearance/                         appearance snapshot builder and customize byte names (pure)
  Achievements/                       achievement progress readings, held until the website stores them
  Occult/                             live Occult Crescent tracker, knowledge-level observer, Phantom Blue
                                      Mage spell filter
  Beastmaster/                        tamed beasts from the Master's Bestiary and the Crucible NPC's
                                      rank record; Crucible/ run sharing
  Onboarding/                         first-run wizard steps, token checks
  Diagnostics/                        log-once failure memory, Debug-only unlock-slot audit
  Windows/                            ImGui windows (WindowSystem)
  images/                             icon.png, the hand-made plugin icon
tests/XIVShinies.SyncPlugin.Tests/    xUnit — pure logic only
```

The manifest's descriptive fields live in `XIVShinies.SyncPlugin.json`; the SDK merges in
`AssemblyVersion` (from `<Version>` in the csproj), `InternalName` (assembly name), and
`DalamudApiLevel` (from the SDK version) at build time. `<Version>` is bumped per release by
the `/releasing` flow (see `.claude/skills/releasing/`), never by hand outside it.

`repo.json` repeats every field of `XIVShinies.SyncPlugin.json` (name, tagline, description, tags,
gallery images…) word for word; `PluginMeta`'s name, source link and tagline pieces (the ones the
settings masthead draws) match the manifest's `Name`, `RepoUrl` and `Punchline`; and the
`Description` stays within `StoreListingTests.DescriptionMaxLength`. `StoreListingTests` fails
`dotnet test`, and with it the pull request's build check, when any of these breaks. The fields only
`repo.json` carries (the build-stamped fields and the download links) are the `/releasing` flow's
to set, and the Release workflow checks the version and download links against the tag.

The README's header links to exactly the masthead's site, Discord and sponsor links
(`BackendUrl.Default`, `PluginMeta.DiscordUrl`, `PluginMeta.SponsorUrl`). Change a link in both
places; `ReadmeTests` fails `dotnet test` when the header's links and those three differ. The
Discord invite workflow (`invite.yml`) asks Discord's API whether `PluginMeta.DiscordUrl` still
opens. It runs every week and on a pull request that changes `PluginMeta.cs`, and stays out of
main's required checks. When a weekly or manual run fails, it posts to the admin Discord channel
through the `DISCORD_ADMIN_WEBHOOK_URL` repository secret.

## Build & test

```powershell
dotnet build      # Release produces the loadable DLL + merged manifest under bin/Release/
dotnet test       # xUnit suite
```

- Requires the **.NET 10 SDK** and a **XIVLauncher** install that has launched the game
  once — the build references the Dalamud dev libraries under
  `%AppData%\XIVLauncher\addon\Hooks\dev` (resolved automatically by the SDK).
- `bin/`, `obj/`, and `dist/` are git-ignored. A Release build also emits a
  DalamudPackager `latest.zip` — build artifacts, never committed.

### Loading in-game (manual QA)

`/xlsettings` → Experimental → Dev Plugin Locations → point it at the **built DLL**,
`src\XIVShinies.SyncPlugin\bin\Release\XIVShinies.SyncPlugin.dll` (Dalamud reads the manifest
`.json` sitting next to it), then **click Save** — until it is saved the location never
registers and `/xlplugins` shows no Dev Tools section at all. Then enable the plugin in
`/xlplugins` → Dev Tools → Installed Dev Plugins and run `/shinies`. Use `/xllog` to see the
plugin's log output.

### Screenshots of the upload log

The log's interesting rows are slow or expensive to reach honestly — the scheduled sync is half
an hour away, a "(changed)" mark needs a real acquisition, and the proof note needs the server to
derive a relic step. A **Debug** build can stage all of them at once:

```powershell
dotnet build                      # Debug; the seeding is compiled out of Release entirely
```

Point Dev Plugin Locations at `src\XIVShinies.SyncPlugin\bin\Debug\XIVShinies.SyncPlugin.dll`
instead, then in game:

```
/shinies seedlog          # fill the log with plausible rows
/shinies seedlog 0.7.0    # …and draw that version in the masthead
```

The version is typed rather than derived because screenshots are taken **before** the release
flow sets `<Version>`, and that flow is the only thing that may write it. It changes the masthead
only — uploads and the pasted diagnostic still carry the real one.

**Seed after the login sync, not before it.** Reloading the plugin queues a login sync that fires
about ten seconds after the character loads, and it overwrites the seeded state — it records a real
upload row and re-reads every collection, so a collection it cannot read (phantom jobs outside the
Crescent) gets its "not read yet" note back. Reload, wait for the sync, then seed.

Capture promptly for the same reason: any later sync records a genuine row that diffs against the
seeded ones and lights up "(changed)" everywhere, and logging out or switching character clears the
log. On the shipped **Release** build the argument is not compiled in, so `/shinies seedlog`
just toggles the window like any other unrecognized argument.

### Auditing the mount unlock slots

`mounts` declares itself a complete list, which is only honest while every `Mount` row the game's
unlock bitmask cannot answer for is unobtainable padding. A patch that adds mounts could put a real
collectable in that gap and silently falsify the claim, so `docs/api-contract.md`'s mount and minion
id-space bullet says to re-check. This is the command that does it:

```
/shinies dumpslots        # counts, plus every slotless row that carries a name
```

Debug build only, same setup as the seeding command above, and **log in first** — the unlock check
answers "not unlocked" for everything at the title screen, so a run there prints a clean-looking
result that measured nothing. The answer goes to `/xllog`, not the screen. Check each name it
prints against the game's own Mount Guide: a name that appears there is a real mount the plugin
cannot report, and `mounts` would have to stop declaring completeness.

Minions need no equivalent audit — their bitmask is sized to the `Companion` sheet's row count and
indexed by row id, so every row has a bit.

### Investigating the beast rank record after a game patch

Each beast's rank is read from a record the game loads into the Crucible of the Unbroken NPC's
conversation when the player talks to them. Its place in memory is not published, so a patch can
move it. Each held beast also has an HP record there with a shape that most moves break,
even when every beast reads the same rank and EXP (see `BeastRankRecord` for the moves it cannot
catch). A move usually breaks the marker first, which reads as a record not yet filled: nothing
goes up and nothing is logged. A record whose marker passes but whose checks fail is refused
instead, and `/xllog` warns once. Either way, when ranks stop arriving after a patch, even after
talking to the NPC again, look at the record:

```
/shinies dumpranks        # at the Crucible's entrance, after talking to its NPC
```

Debug build only, same setup as the seeding command above. It writes whether the record passes its
checks and, for each beast, its rank, EXP and HP record to `/xllog`. Open the NPC's "View the
Master's Bestiary", select several beasts, and compare each detail panel's rank and EXP (`67/100`)
with the dump's line for that number; a beast's HP in a Crucible run's team window, before any feed,
matches its HP record's figure for the board being run (the first figure on the first board, through
the last on the fifth). If either check fails, the record has moved: find its new place
(`RankRecordOffset`) and release.

### Checking the way back from a character that could not be read

Reading the logged-in character gives up when reading it fails or its name or home world never
becomes readable, and only a "Sync now" press or the next login starts it again. An ordinary
session never gets there, so a Debug build can put the plugin in that state:

```
/shinies forgetcharacter  # logged in, after the login sync
```

Same setup as the seeding command above. While a collection is switched on, or a ticked live
tracker or Crucible sharing is one the website offers and has switched on, the sync card says the
character could not be read and "Sync now" is live; each such sharing card says so too. With
nothing waiting on the character, the card keeps its line saying why nothing is collected, and the
button stays off. In the first case, press Sync now: the lines clear, `/xllog` shows "Character
loaded; queuing a login sync." (a Debug-level line, so set `/xllog` to show Debug), and sharing
resumes.

## Testing philosophy — pure logic vs. game surfaces

Be honest about this split; do not fake it.

- **xUnit covers pure logic only**: payload/DTO (de)serialization round-trips, the auth
  state machine, diffing, debounce/interval scheduling (abstract the clock), kill-switch
  precedence, armoire bit→item mapping. Keep this logic in Dalamud-free classes (like
  `PluginMeta`) so the test project links it without pulling in game services. The test
  project references the plugin project directly and shares its `net10.0-windows` TFM.
- **Game-API surfaces get in-game QA, not unit tests**: anything that touches
  `IUnlockState`, `IPlayerState`, `IDataManager`, `InventoryManager`, `ItemFinderModule`,
  or live HTTP. These are exercised via in-game QA (the user drives the game, Claude
  verifies the resulting data), because Dalamud services can't be instantiated outside the
  game process.
- **TDD where the logic is pure**: failing test → run (expect FAIL) → minimal code → run
  (expect PASS).

## Dalamud / FFXIVClientStructs conventions

- **Injected services** use `[PluginService]` static properties on `Plugin` (see
  `Plugin.cs`); construct-time wiring, disposed in reverse in `Dispose()`. Unregister
  every handler/event you add (command handlers, `UiBuilder` callbacks, `WindowSystem`).
- **ImGui** is `Dalamud.Bindings.ImGui` (not `ImGuiNET`) at API 15.
- **`ImplicitUsings` is off** — add explicit `using System;` etc. Match the existing files:
  file-scoped namespaces, `using`s outside the namespace, `System.*` directives first. The
  `.editorconfig` and `.gitignore` are goatcorp's SamplePlugin baselines (the Dalamud-standard
  configs), so formatting and ignores match what reviewers expect.
- **Never block the framework thread.** Read game state (`IUnlockState`, `IPlayerState`,
  inventory) on the framework thread; do HTTP and other heavy work OFF it (async). Never
  `.Wait()`/`.Result` on a framework-thread task — it deadlocks the game. Marshal with
  `IFramework.RunOnFrameworkThread`/`RunOnTick` when you must touch game state from elsewhere.
- **No unprompted windows** — open UI only from `/shinies`, the installer's open/config
  buttons, or the first-run wizard, never automatically on load. Use the Windowing API
  (`WindowSystem`) for every window.

## Player-facing text

- **Name the website by its address, never "the server".** Text the plugin draws gets the address
  from `BackendUrl.DisplayHost`, because the backend URL is a setting. The sentences for something
  the website has switched off, or does not offer, come from `ServerOffCopy`. A collection's own
  copy writes `HostPlaceholder.Token`, and the surface that draws it fills in the address.
- **A sentence about a control is true in every state that control can reach.** When a state would
  make it false, reword the sentence rather than add a mechanism to back it.

## Dalamud compliance (gates official-repo approval)

The plugin targets eventual submission to the official Dalamud repo, whose review enforces
the following. Treat them as hard requirements — a miss can mean rejection or a ban, not a
nit (sources: dalamud.dev `plugin-publishing/restrictions`, `plugin-development/technical-considerations`):

- **Local player only.** The rule: your plugin must not "collect account IDs of player
  characters beyond your own **in any form, regardless of the intended use**". It is
  ban-enforced. In practice: never read the object table or party list; only the local
  player (`IPlayerState` / `ClientState.LocalContentId`, and `Control.GetLocalPlayer()` for the
  character itself).
- **Hash player identifiers client-side.** Dalamud's wording is a recommendation —
  "whenever feasible, plugins **should** hash information about the local player (such as
  the player's Content ID or name) on the client side" — but this project treats it as a
  hard requirement: SHA-256 the ContentId before it leaves the process, the raw ulong never
  travels and never lands in logs, config, or request bodies, and the digest stays
  deterministic across sessions (fixed byte representation). The player's own retainer ids
  get the same treatment (`RetainerIdHash`).
- **Network (documented rules):** HTTPS only, with the server's certificate "issued from a
  trusted certificate authority such as Let's Encrypt"; connect by **DNS hostname, never a raw
  IP** (no loopback exemption is stated — use `localhost`, not `127.0.0.1`); minimize the data
  sent; and keep the backend URL **user-overridable**. Base URL `https://xiv-shinies.com`.
  *Our own convention, not a Dalamud rule:* send `User-Agent: XIVShinies.SyncPlugin/<version>`.
- **Explicit opt-in before any upload.** Dalamud's documented rules are two distinct things:
  never interact with the **game servers** without direct user action, and users must
  **explicitly opt in** to non-essential data collection. Both apply here: no silent first-run
  upload, and uploads are user-chosen (onboarding consent) and login/event/interval-driven,
  never a tight poll. Disclose exactly what is sent.
- **No plugin-usage fingerprinting.** Any analytics identifier must be pseudo-random or
  absent and user-resettable; send nothing that lets a third party detect plugin usage beyond
  what the user authorizes. (The auth token is a user-supplied credential, not analytics.)
- **Full teardown.** `Dispose()` must reverse everything the constructor wired — command
  handlers, `UiBuilder` callbacks, `WindowSystem`, events.
- **Reproducible from public source.** No obfuscation, no downloading or loading external
  code/native binaries at runtime, no self-updating, and no timestamp/auto-increment version
  numbers.

## Monotonic-write awareness

The server treats every upload as monotonic (one category excepted, below): collections only
grow, absence never clears a flag, partial uploads are always safe. The plugin must reflect this — send what was
readable, omit what wasn't (e.g. omit `achievements` when the list isn't loaded rather than
sending an empty array), and never treat an absent category as "cleared".

In an **id list**, the **one** way an absent id gains meaning is a completeness declaration: a collection whose
`CategoryInfo` sets `EnumeratesCompleteDomain = true` has its collector pass that through to the
`CollectResult` (usually `.Ids`; a collection whose domain only becomes readable on the player's
action additionally requires the pass to have earned it — see `tamedBeasts`), and the server may
then surface a manual mark the complete list contradicts. That declaration is a *request*, not a
guarantee — four gates sit between it and the wire, and any of them withholds the claim: an empty
list never carries it, `PayloadCaps` retracts it from a category it had to truncate,
`SyncPayloadBuilder` withholds every declaration on an `unlock`
upload, and that same builder drops a declaration for a category the payload does not actually
carry. Nothing is ever unmarked — but the claim is made about the user's own data, so it must be
true. Claim it only when the collector can enumerate everything in the **server's catalog** whose
absence the server may take as evidence, not merely everything the game will answer for; `false`
(the default) is always safe. `TripleTriadNpcCollector` is the worked example of declining it.

The declaration lives on `CategoryInfo`, which is Dalamud-free, so `CompletenessDeclarationTests`
can pin the exact set of declaring categories: it fails both when a category stops declaring and
when a new one starts. A collection that declares completeness has to be added to that set.

The `glamour` category is the exception by design. Its payload is the character's **current
holdings**, not a list that only grows, so for a place read as current, a missing piece is
evidence it has left; each source's state travels in `itemSources`, built by `StorageSources`, the
same class whose predicates gate the reads, and which retainers were read travels in the facts'
own `retainers` list. That is why `GlamourCollector` omits a container it did not read rather
than sending `[]`, why a list or held count over its cap withholds the whole category rather than
being truncated or clamped, and why, whenever it cannot be sure what it reads is current, it skips
the whole pass rather than send a partial picture. `GlamourCollector` (its
class remarks and `Collect`) and the `glamour` bullet in `docs/api-contract.md` list the
conditions. It makes no completeness declaration — `CollectResult.Glamour` takes none — and is
never part of an `unlock` upload.

Of the sync response's `stored…` keys, the plugin acts only on a **store confirmation**. A
collection whose `CategoryInfo` sets `StoredResponseKey` sends each fact until a response carries
that key, then drops what that upload sent; without the key the facts stay held. Achievement
progress uses it, because a re-sent reading would bring back progress the player deleted on the
website. `StoreConfirmationDeclarationTests` pins each key, since one the server sends for any other
reason would drop facts it never stored.

## Extensibility contract

Adding a collection must be **one new `ICollector` class** and nothing else. The
orchestrator and settings UI iterate the registered collectors and must contain **zero
category-name branches** (e.g. the achievements "open your list" hint surfaces via a
collector's skip reason, not a special case). Guard this with a test that runs a fake
registered collector through payload assembly and settings enumeration.

A collection that must wait for the server to name it, sends one record rather than a list, or reads
the storage containers says so through a self-description flag on `CategoryInfo`
(`RequiresServerSupport`, `IsSingleRecord`, `ReadsStorage`, alongside `UsesItemManifest`), never
through a category-name branch. `SelfDescriptionDeclarationTests` pins which categories set each
flag, so a new collection that sets one has to be added there.

**The one sanctioned exception is a collection driven by a server manifest**, which also
brings its `/config` field on `ConfigResponse`, a `Read`/`Truncated` derivation on
`CollectContext`, and the `ManifestCatalog` entry that ties them to a category. The
derivation differs per manifest (the item manifest is a consent-gated union across enabled
groups when the server sends groups and a flat list otherwise; the quest-sequence manifest is
always flat), and it cannot live on the collector: every manifest-driven collector reads the
game and so is verifiable only by in-game QA, which would put the derivation out of reach of
the unit suite. Those three pieces are all Dalamud-free and unit-tested, and the catalog entry
is the only place a category is named — there is never a category-name branch outside it.

## Commits, PRs, releases

Project-scoped skills live in `.claude/skills/`:

- **committing-code** — conventional commits, gated on `dotnet build` + `dotnet test`.
- **opening-pull-requests** — draft-by-default PR flow with a dotnet test plan.
- **reviewing-code-changes** — parallel-subagent quality gate: C# correctness + contract
  conformance, Dalamud compliance, comment quality, and test coverage.
- **working-in-worktrees** — working on a branch outside the main checkout: setup under
  `.claude/worktrees/`, swapping the in-game dev build without clobbering the shared plugin
  config, and post-merge cleanup.
- **releasing** — two-phase release flow (changelog entry → version/repo.json release PR,
  each gated on user approval), then a `vX.Y.Z` tag pushed to `main` after the squash merge;
  the tag-triggered Release workflow verifies every version surface agrees and publishes the
  GitHub Release that `repo.json` points at. The Discord **#releases** announcement is a
  separate, manually-dispatched workflow (`announce.yml`) run as the release's very last
  step and **only with the maintainer's explicit approval** — it carries the release notes,
  with screenshots attached from `images/releases/vX.Y.Z/` when that folder is committed
  before the release PR merges. The workflow refuses a release that is not the next one due an
  announcement unless it is dispatched with `out_of_order`.
  Releases are never built or published from a developer machine. Official-repo submission (later) still needs a `manifest.toml` placed
  under `testing/live/` in DalamudPluginsD17 (new plugins start on the testing track), one
  plugin per PR, and the AI-use level (**copilot**) disclosed in that PR's description; the
  required `images/icon.png` (1:1, 64–512px, hand-made — **not** AI-generated, per Dalamud's
  AI policy) already ships in the repo.

**Never commit without the user's express approval.** Never add `Co-Authored-By`,
`Signed-off-by`, "Generated with", or any AI/authorship signature to commits or PRs — AI
involvement is disclosed centrally in [`AI-DECLARATION.md`](AI-DECLARATION.md) (following
Dalamud's AI policy and the AI-DECLARATION.md standard), so per-commit/PR trailers are
redundant and would drift out of sync with that single source of truth.

## Environment (Windows)

- Shell is **Windows PowerShell 5.1**. `git` and `gh` are installed but may not be on the
  spawned shell's PATH — prefix `$env:PATH = "C:\Program Files\Git\cmd;" + $env:PATH;` when
  a shell can't find `git`, and invoke `gh` by full path
  (`& "C:\Program Files\GitHub CLI\gh.exe"`).
- `dotnet build` / `dotnet test` / `dotnet restore` are allowlisted in
  `.claude/settings.local.json` (git-ignored, per-developer — so the allowlist is never
  committed to the public repo) to cut permission prompts.
