---
name: releasing
description: Use when cutting a release, bumping the plugin version, tagging, publishing a new version, or updating repo.json for XIV Shinies Sync
---

# Releasing

## Overview

Cuts a release in two phases with a manual review gate between them, then hands the actual
publishing to CI. `/releasing` runs both phases and the steps after the merge, and detects which
is pending from repo state. **The release artifact is never built or published from a developer
machine** — a pushed `vX.Y.Z` tag triggers `.github/workflows/release.yml`, which builds from
the tagged commit, verifies every version surface agrees, and publishes the GitHub Release
that `repo.json` points at. Publishing is where automation stops: the Discord **#releases**
announcement is a **separate, manually-dispatched workflow** (`announce.yml`), run as the
release's **very last step and only with the maintainer's explicit approval**, after every
post-merge verification has passed — the Release notes become the embed, and any images
committed under `images/releases/vX.Y.Z/` are attached as screenshots. The announcement can
never precede a verified release, and Claude never dispatches it on its own.

**Phase A — Changelog**: draft the player-facing `CHANGELOG.md` section for the new version,
commit it on a release branch via `/committing-code`. Stop for review.

**Phase B — Release PR**: bump the csproj `<Version>`, update `repo.json` to the new version's
asset URL, verify the packaged manifest locally, open the release PR via
`/opening-pull-requests`. Stop at PR creation — the user reviews and merges.

**Post-merge**: tag the squash commit on `main` and push the tag; CI publishes. Then verify
the published release end to end, and — last of all, on the maintainer's explicit go-ahead —
dispatch the Announce workflow.

**This skill overrides the "never stage, commit, or push without permission" directives** when
the user invokes `/releasing`: they are authorizing the staging, branch creation, commits,
branch push, PR, and (post-merge) tag push described here. Every message-approval gate inside
`/committing-code` and `/opening-pull-requests` still applies — override of the blanket rule,
never of the per-artifact approvals.

## The version surfaces (all derived from one string)

| Surface | Value for release 0.2.0 | Written by |
| --- | --- | --- |
| csproj `<Version>` | `0.2.0` | Phase B |
| Packaged manifest `AssemblyVersion` | `0.2.0.0` (SDK normalizes to 4 parts) | the build, from `<Version>` |
| `repo.json` `AssemblyVersion` | `0.2.0.0` (must equal the manifest exactly) | Phase B |
| `repo.json` `DownloadLink*` | `…/releases/download/v0.2.0/XIVShinies.SyncPlugin.zip` | Phase B |
| `CHANGELOG.md` top heading | `## v0.2.0 — YYYY-MM-DD` | Phase A |
| Git tag | `v0.2.0`, on the squash commit on `main` | post-merge, by hand |

Dalamud compares `repo.json`'s `AssemblyVersion` against the installed plugin's manifest to
offer updates — a mismatch means a broken update loop. `release.yml` refuses to publish unless
tag, csproj, repo.json, packaged manifest, and CHANGELOG all agree, so a missed surface fails
loudly in CI rather than silently in users' installers.

## Usage

```
/releasing patch|minor|major   # bump type for the new version
/releasing                     # recommend a bump type from the commits, then confirm
```

## Process

```dot
digraph release_flow {
    rankdir=TB;
    invoke [label="/releasing invoked" shape=oval];
    preflight [label="0. Preflight: clean tree" shape=box];
    last [label="Last release merged,\ntagged and verified?" shape=diamond];
    current [label="Up to date with origin/main" shape=box];
    detect [label="CHANGELOG top version\nvs csproj <Version>?" shape=diamond];

    subgraph cluster_a {
        label="Phase A — Changelog";
        a_gates [label="A1. dotnet build + test green" shape=box];
        a_draft [label="A2. Draft CHANGELOG section\nfrom commits since last tag" shape=box];
        a_approve [label="A3. User approves text?" shape=diamond];
        a_branch [label="A4. On main? branch release/vX.Y.Z" shape=box];
        a_commit [label="A5. Stage + /committing-code" shape=box style=bold];
        a_stop [label="A6. STOP — review, re-run /releasing" shape=box];
    }

    subgraph cluster_b {
        label="Phase B — Release PR";
        b_gates [label="B1. dotnet build + test green" shape=box];
        b_edit [label="B2. Bump <Version>,\nupdate repo.json" shape=box];
        b_verify [label="B3. Release build; packaged manifest\nAssemblyVersion == X.Y.Z.0" shape=box];
        b_shots [label="B4. Screenshots for Discord\n(optional) images/releases/vX.Y.Z/" shape=box];
        b_commit [label="B5. Stage + /committing-code" shape=box style=bold];
        b_pr [label="B6. /opening-pull-requests\nwith post-merge checklist" shape=box style=bold];
        b_stop [label="B7. STOP — user merges" shape=box];
    }

    tag [label="Post-merge: pull main,\ntag vX.Y.Z, push tag" shape=box];
    ci [label="release.yml verifies + publishes" shape=oval];
    verify [label="Verify the published release\n(asset URL, repo.json, in-game)" shape=box];
    announce [label="LAST: previous release announced?\nmaintainer approves,\nannounce.yml dispatched" shape=box style=bold];

    invoke -> preflight -> last;
    last -> current [label="yes"];
    last -> b_stop [label="not merged"];
    last -> tag [label="merged, not tagged"];
    last -> verify [label="tagged, boxes open"];
    current -> detect;
    detect -> a_gates [label="equal: A pending"];
    detect -> b_gates [label="changelog ahead: B pending"];
    a_gates -> a_draft -> a_approve;
    a_approve -> a_branch [label="yes"];
    a_branch -> a_commit -> a_stop;
    b_gates -> b_edit -> b_verify -> b_shots -> b_commit -> b_pr -> b_stop;
    b_stop -> tag [label="user merges"];
    tag -> ci -> verify -> announce;
}
```

### Step 0 — Preflight (always)

1. **Clean tree.** `git status --porcelain` must be empty. If not, invoke `/committing-code`
   to land the in-progress work first — release commits stay tiny and single-purpose.
2. **Finish the last release first.** Run `git fetch origin`, then compare the csproj
   `<Version>` on `origin/main` with the tags and with this branch:

   ```powershell
   git show origin/main:src/XIVShinies.SyncPlugin/XIVShinies.SyncPlugin.csproj
   git ls-remote --tags origin vX.Y.Z      # X.Y.Z is the <Version> the line above printed
   & "C:\Program Files\GitHub CLI\gh.exe" pr list --state all --search "chore release in:title sort:updated-desc" --limit 5 --json number,title,state,body
   ```

   Take the first row that matches:

   | State | Do this |
   | --- | --- |
   | `main`'s version has no tag | Its release PR is merged and the tag is due: go to **Post-merge**. Skip the rest of this step, because the release branch must not be rebased after its squash merge. |
   | Its release PR has unticked boxes | Go to **Post-merge** and pick up at the first one. Then come back for the release you were asked for. If the user chooses to leave a box open, carry on with the rows below. |
   | This branch's version is ahead of `main`'s | Phase B is committed but not merged. Open the release PR if there is none (B6); otherwise say it waits for the merge. **Stop** either way. |
   | None of these | The last release is finished: continue. |
3. **Up to date.** `git rev-list --count HEAD..origin/main` must be 0.
   If behind, show the missing commits and rebase before continuing — especially if any touch
   this skill or the workflows (a stale branch means running a stale release process).
4. **Phase detect.** Compare `CHANGELOG.md`'s top `## vX.Y.Z` heading (absent = treat as the
   csproj version, i.e. Phase A pending) against the csproj `<Version>`:
   - equal → **Phase A** (no entry for the next version yet)
   - changelog ahead → **Phase B**
   - changelog behind → confused state; stop and ask.

### Phase A — Changelog

1. Run `dotnet build` and `dotnet test` — both must be clean (0 warnings, 0 failures).
2. Determine the new version: current `<Version>` + the bump type (recommend one from
   `git log "$(git describe --tags --abbrev=0)..HEAD" --oneline` when not given; before any
   first tag exists, review the full history). Draft the section:

   ```markdown
   ## v0.2.0 — 2026-07-18

   - Player-facing change, present tense, one line
   - Another change
   ```

   Write for players installing the plugin, not for developers: no internal refactors, no
   file names, no PR numbers. This section becomes the GitHub Release notes verbatim — and
   the Discord announcement's embed text. Three hard style rules, matching the web app's
   changelog so the two products read as one voice in the shared #releases channel:
   - **Every bullet starts with a verb** (Stop, Support, Link, Show, Count, Fix, …) —
     "Count outfit gear toward relic proofs", never "Outfit gear now counts…".
   - **Keep each bullet to at most 60 characters**: at the embed's rendered width on
     desktop that is one line, and a bullet that wraps mid-sentence reads worse in Discord
     than a shorter one that says less.
   - **Keep the section to at most six bullets**, each a headline a player would notice.
     Copy and reliability fixes stay in the commits; fold related changes into one
     headline rather than listing one bullet per pull request.
3. Present the section as plain text for approval. Wait.
4. If on `main`, `git switch -c release/vX.Y.Z`; on any other branch, stay put and say so.
5. Insert the section directly under the CHANGELOG's intro (newest first), stage the file,
   and invoke `/committing-code` (suggested: `docs: add the vX.Y.Z changelog entry`).
6. **Stop.** Tell the user to review the entry and re-run `/releasing` for Phase B. Do NOT
   open a PR for Phase A alone: Phase B's commit lands on this same release branch, and one
   release PR carries both commits. The gate between phases is the user reviewing the commit
   and re-invoking the skill, not a merge.

### Phase B — Release PR

1. Same gates as A1.
2. Make the two version edits, matching the CHANGELOG's top version `X.Y.Z`:
   - csproj: `<Version>X.Y.Z</Version>`
   - `repo.json` (create from the template below on the first release): set `AssemblyVersion`
     to `X.Y.Z.0` and all three `DownloadLink*` to
     `https://github.com/XIV-Shinies/xiv-shinies-plugin/releases/download/vX.Y.Z/XIVShinies.SyncPlugin.zip`.
     Keep the descriptive fields (Author, Name, Punchline, Description, Tags…) identical to
     the built manifest at `src/XIVShinies.SyncPlugin/bin/Release/XIVShinies.SyncPlugin/XIVShinies.SyncPlugin.json`
     — the manifest is the source; repo.json mirrors it. `StoreListingTests` fails step 3's
     `dotnet test` when repo.json differs from a field of the source manifest
     (`src/XIVShinies.SyncPlugin/XIVShinies.SyncPlugin.json`). It does not compare the
     build-stamped fields (`AssemblyVersion`, `InternalName`, `DalamudApiLevel`) or the download
     links, so those are this step's to get right.
3. `dotnet build --configuration Release -warnaserror`, then verify before anything ships:
   the packaged manifest's `AssemblyVersion` equals `X.Y.Z.0`, and
   `bin/Release/XIVShinies.SyncPlugin/latest.zip` exists. Run `dotnet test` too.
4. **Screenshots for the Discord announcement (optional).** If this release should be
   announced with images, ask the user for them and commit them as
   `images/releases/vX.Y.Z/*.png` in this same PR — the Announce workflow reads them from
   `main`'s checkout, so committing them in the release PR guarantees they are merged before
   the announcement is ever dispatched. They
   post in filename order (numeric-aware, so `1-`, `2-`, … `10-` orders naturally); at
   most **10** are attached — extras are dropped with only a CI-log warning, so keep the
   folder to ten or fewer. No folder means a text-only announcement, which is fine.
5. Stage the csproj + repo.json (+ README, first release only: remove the pre-release
   caveats — the status blockquote near the top and the "(once released)" qualifier on the
   install heading) and invoke `/committing-code` (suggested: `chore(release): vX.Y.Z`).
6. Invoke `/opening-pull-requests`. Title `chore(release): vX.Y.Z`; body must carry the
   changelog bullets (they double as reviewer-facing release notes) and this post-merge
   checklist:

   ```markdown
   ## Post-merge checklist

   - [ ] `git switch main`, then `git pull --ff-only origin main`
   - [ ] `git tag vX.Y.Z <squash commit>`, then `git push origin vX.Y.Z`
   - [ ] Watch the Release workflow publish the GitHub Release with XIVShinies.SyncPlugin.zip
   - [ ] Verify raw repo.json serves the new AssemblyVersion and the asset URL returns 200
   - [ ] In-game: the custom-repo install/update works via /xlplugins
   ```

   The checklist ends at the in-game check. The announcement is not a pull request item: it
   has its own section below and waits for the maintainer's go-ahead.
7. **Stop.** The user reviews CI and merges.

### Post-merge — tag and hand off to CI

Only after the squash merge lands on `main`. Run these one at a time and stop at the first
failure: a tag publishes whatever commit it is on.

```powershell
git switch main
git pull --ff-only origin main
git log --oneline -10            # find the release PR's squash commit, chore(release): vX.Y.Z
git tag vX.Y.Z <squash commit>   # the code the release PR reviewed, even if main has moved on
git push origin vX.Y.Z
```

`release.yml` now builds from the tagged commit, re-verifies every version surface, and
publishes the release. The `protect-release-tags` ruleset makes pushed `v*` tags immutable —
a mistagged release is fixed by an admin deliberately deleting the tag (bypass), never by
moving it.

**Check off the release PR's checkboxes as the post-merge steps complete**, all of them before
the announcement. The PR body's test-plan and post-merge checklists are the release's record; a
merged release PR with unchecked boxes reads as unverified forever. Tick each box only once its
item is actually confirmed (the workflow published, the asset URL answers, the in-game update
worked), then write the body back:

```powershell
& "C:\Program Files\GitHub CLI\gh.exe" pr view <N> --json body -q .body   # flip - [ ] to - [x] for verified items
& "C:\Program Files\GitHub CLI\gh.exe" pr edit <N> --body-file <edited-body.md>
```

Never tick a box for a step that was skipped or is still pending — an honest unchecked box
beats a false record.

### The announcement — very last, and only on explicit approval

The Discord announcement **never fires automatically**. It is the final step of the whole
release, after every post-merge box is verified:

1. Confirm the checklist items are genuinely done: the Release workflow succeeded,
   raw `repo.json` serves the new `AssemblyVersion`, the asset URL returns 200, and the
   in-game update worked.
2. **Confirm this is the next announcement due.** Announcements post in release order, and
   a release whose announcement was held back is easy to forget:

   ```powershell
   node .github/scripts/check-announcement-order.mjs vX.Y.Z
   ```

   When it refuses, **stop and tell the maintainer** what it printed. They decide whether a
   waiting release goes out first or is passed over; that answer is the approval for each
   announcement it names, oldest first, each once the run before it has finished. Approval to
   announce this release, given before the maintainer knew, does not cover posting out of order.
   The check counts successful runs only, so read the log of a failed one
   (`gh run view <id> --log`): it may have posted before failing.
3. **Ask the maintainer for explicit approval to announce**, unless their answer in step 2
   already named this release. Verification passing is not approval; a literal "yes, announce
   it" (or the maintainer dispatching the workflow themselves) is. If anything upstream looked
   wrong, or a coordinated release (for example the web app's) has not landed yet, hold here —
   an unannounced good release costs nothing, a premature announcement cannot be unposted.
4. Only then dispatch, and watch the run post in #releases:

   ```powershell
   & "C:\Program Files\GitHub CLI\gh.exe" workflow run announce.yml -f tag=vX.Y.Z
   ```

   The workflow runs the same check. Add `-f out_of_order=true` only when the maintainer's
   answer in step 2 passes a release over, or posts one older than the newest announced release.

`announce.yml` also refuses a missing or draft release. Re-running it double-posts — re-run
only when the failed run demonstrably posted nothing.

## Red Flags — STOP

| Excuse | Reality |
| ------ | ------- |
| "The versions match, so the next changelog is due" | They also match right after a merge, before the tag. Step 0 looks for the tag first. |
| "I'll build the zip locally and `gh release create`" | CI builds from the tagged commit. A local zip is unreproducible, and `gh release create` collides with the release the workflow publishes for the same tag. Push the tag; touch nothing else. |
| "Release notes can live in the PR body, skip CHANGELOG.md" | `release.yml` publishes the CHANGELOG's top section and **fails the release** if the tag's section is missing. The changelog is the notes. |
| "Changelog and bump in one PR saves a round trip" | Two phases with a review gate between them. Content gets reviewed before mechanics. |
| "Tag the release branch before merging" | Squash merge discards branch commits — the tag would point at a commit unreachable from `main`. Tag the squash commit on `main` after the merge, always. |
| "Bump the csproj, repo.json can catch up later" | Every surface ships together in the release PR or CI refuses the tag. There is no later. |
| "AssemblyVersion is 0.2.0 — three parts is fine" | The SDK normalizes to four parts (`0.2.0.0`); repo.json must match the packaged manifest exactly or update detection breaks. |
| "We're behind schedule, skip the approval gates" | Publishing to every installed client is the worst moment to skip review. The gates are the process. |
| "Push the tag now, the PR will merge in a minute" | The tag must point at the merged squash commit, which does not exist until the merge. Wait. |
| "CI is slow, I'll `gh pr merge` myself to speed it up" | The user merges release PRs. Stop at PR creation. |
| "The release verified clean, I'll dispatch the announcement" | Verification is not approval. The maintainer says "announce it" — or dispatches it themselves — every time. |
| "The older release can be announced afterwards" | Announcements post in release order. When the order check refuses, the maintainer says which goes first. |
| "The order check refused, I'll set `out_of_order`" | That flag carries the maintainer's decision, made knowing which release it skips. It is never a way past the check. |
| "The Announce run failed, re-run it" | A re-run double-posts if the first run reached Discord. Re-run only when the log proves nothing posted. |

## repo.json template (first release)

```json
[
  {
    "Author": "Noranda",
    "Name": "XIV Shinies Sync",
    "InternalName": "XIVShinies.SyncPlugin",
    "AssemblyVersion": "X.Y.Z.0",
    "Description": "(copy from the built manifest)",
    "Punchline": "(copy from the built manifest)",
    "ApplicableVersion": "any",
    "RepoUrl": "https://github.com/XIV-Shinies/xiv-shinies-plugin",
    "DalamudApiLevel": 15,
    "Tags": ["collection", "sync", "quests", "achievements", "mounts", "minions", "relics"],
    "CategoryTags": ["utility"],
    "IconUrl": "https://raw.githubusercontent.com/XIV-Shinies/xiv-shinies-plugin/main/src/XIVShinies.SyncPlugin/images/icon.png",
    "ImageUrls": [],
    "DownloadLinkInstall": "https://github.com/XIV-Shinies/xiv-shinies-plugin/releases/download/vX.Y.Z/XIVShinies.SyncPlugin.zip",
    "DownloadLinkUpdate": "https://github.com/XIV-Shinies/xiv-shinies-plugin/releases/download/vX.Y.Z/XIVShinies.SyncPlugin.zip",
    "DownloadLinkTesting": "https://github.com/XIV-Shinies/xiv-shinies-plugin/releases/download/vX.Y.Z/XIVShinies.SyncPlugin.zip"
  }
]
```

`DalamudApiLevel` must track the SDK major version in the csproj whenever it bumps.
`ImageUrls` may list up to five raw URLs to `images/gallery/*.png` — the resized installer
copies, capped at 730×380 because Dalamud rejects anything larger outright (see
`images/gallery/README.md`). Keep this list identical to the plugin manifest's: Dalamud reads
an installed plugin's gallery from the manifest baked into its zip, so a gallery change only
reaches existing users in the next release, while `repo.json` covers the available-plugins
listing. Do not add `LastUpdate`/`DownloadCount` — server-computed fields other repos carry
are noise in a hand-maintained pluginmaster.
