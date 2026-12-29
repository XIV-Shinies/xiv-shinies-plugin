// Fails when a release is not the next one due an announcement, so announcements go out in release
// order. The next one due is the oldest release published after the newest announced one, so a
// release passed over on purpose never holds up the ones after it.
//
// Runs from the Announce workflow (.github/workflows/announce.yml), and by hand before asking to
// announce: node .github/scripts/check-announcement-order.mjs vX.Y.Z
// Dependency-free: Node 20+ ships fetch.

// GitHub Actions sets both variables. By hand, the defaults name the public repository, whose
// releases and workflow runs can be read without a token.
const REPOSITORY = process.env.GITHUB_REPOSITORY ?? "XIV-Shinies/xiv-shinies-plugin";
const API = `${process.env.GITHUB_API_URL ?? "https://api.github.com"}/repos/${REPOSITORY}`;

async function read(path) {
  const token = process.env.GH_TOKEN;
  const headers = token ? { Authorization: `Bearer ${token}` } : {};
  const response = await fetch(`${API}/${path}`, { headers });
  if (!response.ok) throw new Error(`GitHub answered ${response.status} for ${path}.`);
  return response.json();
}

// The position in `releases` of the release this run announced, or -1.
function announcedIndex(run, releases) {
  // The workflow's run-name writes this title.
  const tag = run.display_title.match(/^Announce (v\d+\.\d+\.\d+)$/)?.[1];
  if (tag) return releases.findIndex((release) => release.tag_name === tag);

  // Some runs are titled plain "Announce". Each counts for the newest release out when it ran.
  return releases.findLastIndex((release) => release.published_at <= run.created_at);
}

// Returns the exit code (see check-discord-invite.mjs for why it is not passed to process.exit).
async function checkOrder(tag) {
  // Oldest first. GitHub's timestamps all share one format, so they sort as text.
  const releases = (await read("releases?per_page=100"))
    .filter((release) => !release.draft)
    .sort((a, b) => (a.published_at < b.published_at ? -1 : 1));

  const position = releases.findIndex((release) => release.tag_name === tag);
  if (position === -1) {
    console.error(`${tag} is not a published release.`);
    return 1;
  }

  const { workflow_runs: runs } = await read(
    "actions/workflows/announce.yml/runs?status=success&per_page=100",
  );
  const announced = runs.map((run) => announcedIndex(run, releases));
  const newest = Math.max(-1, ...announced);

  if (announced.includes(position)) {
    console.error(`${tag} is already announced. Announcing it again posts a second message.`);
    return 1;
  }

  if (position < newest) {
    console.error(
      `${tag} is older than ${releases[newest].tag_name}, which is already announced. ` +
        "To post it out of order anyway, set out_of_order.",
    );
    return 1;
  }

  const waiting = releases.slice(newest + 1, position).map((release) => release.tag_name);
  if (waiting.length > 0) {
    console.error(
      `Published before ${tag}, with no successful Announce run: ${waiting.join(", ")}. ` +
        "Announce the oldest first, or set out_of_order to pass over all of them.",
    );
    return 1;
  }

  console.log(`${tag} is the next release due an announcement.`);
  return 0;
}

process.exitCode = await checkOrder(process.argv[2]);
