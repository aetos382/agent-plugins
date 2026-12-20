# Supported platforms

Each Features repository decides which distributions and architectures it supports. This plugin sets the principles that the choice follows, but has no list of its own: `init-repository` asks the user for the lists of a new repository, and proposes them from what upstream currently publishes.

## Where a repository's platforms are defined

The source of truth is the `with` of the `features` job of the CI workflow, and no other file. That job calls the reusable workflow `aetos382/actions/.github/workflows/dev-container-features.yaml`, which tests each Feature:

- **Base images**: the lines of `base-images`, one image each. Every Feature is tested on each of them, so the distributions and releases these images run are the ones the repository supports.
- **Architectures**: the architectures of `runners`, one `<architecture>: <runner label>` per line. Each maps to the runner that tests that architecture natively. Each Feature's `test/<id>/architectures.json` names only these architectures, and the reusable workflow rejects any other name.

The CI workflow is the workflow under `.github/workflows/` with a job whose `uses` is `aetos382/actions/.github/workflows/dev-container-features.yaml@<ref>`: `grep -lF 'uses: aetos382/actions/.github/workflows/dev-container-features.yaml@' .github/workflows/*`. Do not read the lists from any other workflow, even one that tests the Features.

- **The CI workflow exists.** Read the lists from it. Stop and tell the user when they cannot be read: `base-images` or `runners` is missing, is not a block scalar (`|`) written in the workflow (for example an expression), or has a line that is not of the form above.
- **There is no CI workflow.** There is no list, nothing is tested by CI, and so nothing is supported. This plugin has no list to use instead. Where a list is needed, such as to run the tests locally or to choose the image of a scenario, suggest the `init-repository` skill, which creates the CI workflow with lists the user chooses. Until it has run, run no tests locally. When the user declines it and still wants a scenario written, use the image the user names, and say that the scenario is on no repository's list.

Skills and agents read the lists from the workflow each time, and never write the releases, images, or architectures of a repository into their own instructions. Each Feature's `NOTES.md` does name them, as a description of what CI tests, so it is updated whenever the lists change (see "Changing a repository's lists").

## Principles

These hold for every repository, whatever it lists:

- **Scope.** This plugin's rules, templates, and examples cover Debian and Ubuntu on amd64 and arm64, tested on GitHub-hosted runners. A repository may go beyond them, for example with an Alpine image in its list and an `apk` branch in `install.sh`; such parts are the repository's own, and this plugin's rules do not apply to them.
- **Supported means tested by CI.** A platform counts as supported only when the CI workflow runs the Feature on it. A local run on the developer's machine does not count, because it covers only that machine's architecture and is not repeated on every pull request. Each Feature's `NOTES.md` names the distributions, releases, and architectures that CI tests it on.
- **Tags are pinned.** Each base image names a release (`debian:13`, not `debian:latest` or `debian`), optionally with a digest. Under a floating tag, an image moving to a new release would drop the old release from the tests without notice, and could fail every pull request at once. The runners of `runners`, which run the Features, are pinned in the same way, by a label that names a release rather than one such as `ubuntu-latest`. Moving to a newer release is a deliberate change of the repository. Jobs that do not run the Features, such as `targets` or the aggregate job, may use `ubuntu-latest`, since a new release there changes no tested platform.
- **At least one `mcr.microsoft.com/devcontainers/base` image.** Most dev containers that install Features are built on these images, so the Features must be shown to work there. They also have a non-root `vscode` user, which exercises the `_REMOTE_USER` path; the non-root scenarios of the `feature-testing` skill run on them.
- **Architectures on native runners.** Each architecture is tested on a runner of that architecture, not under emulation. An architecture without such a runner cannot be supported.
- **A Feature covers every listed base image and architecture.** A Feature works on every base image of the list. It leaves out an architecture of `runners` only when its upstream publishes no build for it. A Feature whose purpose has no meaning on some distributions follows "Features for one distribution" in the `feature-authoring` skill rather than narrowing the list.

The checks that can be made from the lists alone are: every base image pinned to a release, at least one `devcontainers/base` image, every GitHub-hosted runner of `runners` pinned to a release, and no two architectures of `runners` mapped to the same runner. Whether a runner really is of its architecture cannot be seen from the lists or from a green CI run, since the tests of most Features pass on the wrong architecture too.

## Changing a repository's lists

Change the lists only when the user asks, and change everything that depends on them in the same pull request:

- **Removing a base image**: replace it with an image that stays wherever a test uses it: in every scenario `image` and every `FROM` of a scenario's Dockerfile, in `test/<id>/` and `test/_global/`, and in every `docker run` of a negative test in `test/<id>/negative/`. Keep at least one `mcr.microsoft.com/devcontainers/base` image.
- **Adding or removing a base image**: update the tested distributions in the Limitations of every Feature's `NOTES.md`. A Feature for one distribution also states which of the listed distributions it is for.
- **Adding a base image**: check that its tag is published, as "Choosing a repository's lists" describes. Run the tests of every Feature on it (the `run-feature-tests` skill) before merging, since every Feature now claims support for it.
- **Removing an architecture from `runners`**: remove it from every `test/<id>/architectures.json` and `test/_global/architectures.json`, since the reusable workflow fails a Feature whose file names it, and from the `uname -m` branches of `install.sh` and the Limitations of `NOTES.md` of each Feature, as "Changing the architectures of a Feature" in the `feature-testing` skill describes. A negative test that applies only to that architecture would then exit 77 on every architecture that stays and never run: rewrite it for one that stays, or remove it when the path it covers cannot be reached there, and ask the user which.
- **Adding an architecture to `runners`**: no Feature is tested on it until its `architectures.json` lists it. For each Feature, check that the upstream publishes a build for it, as the `new-feature` skill does, and extend the Feature as "Changing the architectures of a Feature" describes; leave it out only when there is no build.
- **Adding an architecture or changing a runner**: confirm from GitHub's list of hosted runners that the runner's label is of that architecture, as "Choosing a repository's lists" describes. A green CI run does not show it. Nothing else depends on a runner, so after changing one, only run the tests in CI.
- **Whenever a `NOTES.md` changes**: generate the `README.md` files again, as "Repository layout" in the `feature-authoring` skill describes, and commit them in the same pull request.

Then have the `feature-reviewer` agent review the lists, and every Feature unless only a runner changed.

## Choosing a repository's lists

Releases, image tags, and runner labels change over time, so check what upstream publishes now whenever a list is chosen or extended: when `init-repository` proposes the lists of a new repository, and when a base image, an architecture, or a runner is added to an existing one. Never take releases, tags, or labels from memory or from this plugin's examples, whose images are illustrations that are not kept up to date.

Run the commands below one at a time, without pipes, and stop and tell the user when `curl` or `jq` fails, so that a failed request is not mistaken for a missing release. Save the files in a temporary directory outside the repository, written as `${tmp}` below (for example `tmp="$(mktemp -d)"`).

- **Ubuntu LTS releases**: the last two lines of the output are the latest LTS release and the one before it, each with its code name. Fewer than two lines means that the file's format changed: stop and tell the user. The `Supported:` field says whether upgrades are offered, not whether the release is out, so do not use it.

  ```bash
  curl -fsS --retry 3 -o "${tmp}/meta-release-lts" https://changelogs.ubuntu.com/meta-release-lts
  awk '/^Dist:/ { dist = $2 } /^Version:/ && /LTS/ { split($2, p, "."); print p[1] "." p[2], dist }' "${tmp}/meta-release-lts"
  ```

- **Debian stable and oldstable releases**: run with `<suite>` as `stable` and as `oldstable`, and take the major number of `Version` (`13` of `13.1`). Stop and tell the user when either line is missing.

  ```bash
  curl -fsS --retry 3 -o "${tmp}/debian-<suite>-Release" https://deb.debian.org/debian/dists/<suite>/Release
  grep -E '^(Version|Codename):' "${tmp}/debian-<suite>-Release"
  ```

- **A tag of an official Docker Hub image**, such as `debian:13` or `ubuntu:24.04`: the request succeeds when the tag is published, and fails with 404 when it is not.

  ```bash
  curl -fsS --retry 3 -o /dev/null https://hub.docker.com/v2/namespaces/library/repositories/<name>/tags/<tag>
  ```

- **Tags of `mcr.microsoft.com/devcontainers/base`**: the tags of the Ubuntu variants have the form `<major>-ubuntu<version>`. The Ubuntu and Debian variants are built from separate image definitions with their own version numbers, so a major version applies to one family only. The variant for a new Ubuntu release appears weeks after the release.

  ```bash
  curl -fsS --retry 3 -o "${tmp}/mcr-base-tags.json" https://mcr.microsoft.com/v2/devcontainers/base/tags/list
  jq -r '.tags[]' "${tmp}/mcr-base-tags.json" > "${tmp}/mcr-base-tags.txt"
  grep -E '^[0-9]+-ubuntu[0-9]+\.[0-9]+$' "${tmp}/mcr-base-tags.txt"
  ```

- **GitHub-hosted runners**: read the tables of standard runners for public and for private repositories in the [reference of GitHub-hosted runners](https://docs.github.com/en/actions/reference/runners/github-hosted-runners). A label is of the architecture that the tables give for it. Do not count labels marked as preview or beta. Stop and tell the user when the tables cannot be read.

Write the images as `debian:<major>`, `ubuntu:<version>`, and `mcr.microsoft.com/devcontainers/base:<major>-ubuntu<version>`. When proposing lists, the following is one reasonable choice, not a rule:

- **Ubuntu**: the latest LTS release and the one before it. This leaves an LTS release that still has standard support untested for about a year after the next one comes out; a repository that wants to keep it adds it to its list.
- **Debian**: the current stable and oldstable releases.
- **`mcr.microsoft.com/devcontainers/base`**: the variant for each Ubuntu release above, at the newest major version that has that variant. Leave out an Ubuntu release whose variant is not published yet, and say so. When no variant is published at all, the lists cannot follow "At least one `mcr.microsoft.com/devcontainers/base` image": stop and tell the user.
- **Order**: `debian`, then `ubuntu`, then `mcr.microsoft.com/devcontainers/base`, each in ascending order of release.
- **Architectures**: amd64 and arm64, the architectures within the plugin's scope, when GitHub offers standard hosted Linux runners for them to both public and private repositories.
- **Runners**: the labels of the newest Ubuntu LTS release that GitHub offers for every architecture, so that all architectures run the same release. Do not move one architecture to a newer release that only it has. Arm64 runners have no `latest` label in any case.

Then check the proposed lists against the checks at the end of "Principles".

## Architecture names

The architectures of `runners` are the names that the `run-feature-tests` skill matches against `uname -m` of the Docker host, and that the `uname -m` branches of each Feature's `install.sh` correspond to (whatever names the upstream uses inside those branches). The `uname -m` value of each architecture within the plugin's scope:

| Architecture | `uname -m` |
|---|---|
| amd64 | `x86_64` |
| arm64 | `aarch64` |

Other architectures are outside the scope (see "Scope" above).
