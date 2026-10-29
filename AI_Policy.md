# LLM Policy

This document explains how LLM tools have been used in DCLib, what the project
asks of contributors today, and what it does not promise. It is a history as
well as a policy, because the way LLMs are used here has changed over time.

LLM stands for Large Language Model. It is the technology most people mean
today when they say "AI", and it is the only kind this document covers.

# Disclosed LLM Usage: Early Development

Throughout the early phases of the project, GitHub Copilot was used to attempt
to build the engine. Those attempts failed more often than not. What ended up
happening was that the developer had to keep code, move code, and remove code
where it fit. This makes disclosing LLM usage from the earliest commits (#1 to
#30) difficult to impossible, because the output was reshaped by hand until it
could no longer be separated from the developer's own work.

After numerous attempts, the shift was to use GitHub Copilot only for unit
tests, as that was where it was reliable. The core engine remained hand-coded.

GitHub Copilot's free tier was the only tool used for code during this time.

LLM chats were often used as sounding boards for testing architectural ideas
and ruling out problematic ones. They were also used for documentation.

## Development Shift

As the engine became more complete, and the work shifted toward copying
existing patterns, LLM usage was allowed in the engine once again. Copying
existing patterns is a tedious task, and it is one where LLMs are useful.

Letting an LLM make commits was still banned, because it did two things:

1. It allowed the LLM to advertise itself in commits with `Assisted-By` tags.
2. It showed that a developer had not performed their own self-review of the
   code before committing it.

# Current Rules

## 1. Tools are not restricted, responsibility is not delegated

Contributors may use any tools they like, including LLM assistants and LLM
chats. The project does not ban LLM usage, and it does not try to detect it.
Whoever submits a change is responsible for it, and every change is held to the
same standard whatever produced it.

## 2. Humans commit

LLM tools and agents must not commit, push, amend, rebase, merge or open pull
requests. Leave changes in the working tree, review them, and commit them
yourself under your own name. This applies to the maintainer as well.

## 3. No tool-added trailers in commits

Commit messages must not contain attribution trailers added by tools, such as
`Assisted-By`, `Co-authored-by` or `Signed-off-by` lines naming an LLM tool or
agent. CI rejects them. If your tool added one, remove it. This document does
not explain how.

The reasons are the two given above: the tags advertise the tool inside
permanent history, and a tool-added trailer is a sign that the change was
committed without a human looking at it first.

You may mention in the pull request comments that an assistant helped, for
example to point a reviewer at the part you want checked. That is voluntary.
Nothing is penalised for it, and a pull request without such a note makes no
claim either way.

## 4. Two layers of review

1. **Self-review.** Read your own diff in full, run the tests, and make sure
   you can explain every change.
2. **Maintainer review.** A maintainer reviews the pull request. Approval is
   the human sign-off for the project. There is no separate sign-off tag.

The maintainer's own changes pass the same CI checks and are covered by the
self-review checklist in the pull request template.

## 5. Understand what you submit

You must be able to explain your change when asked. Changes may be rejected
for low effort, unclear intent or lack of understanding, without any need to
establish how they were produced. Keep pull requests small and focused, so
that review does not depend on trusting the author.

## 6. Tests describe intended behaviour

New behaviour needs tests, driven through `PuzzleHandler` where practical.
Tests, including LLM-written ones, must check the behaviour the developer has
specified, and not whatever the code happens to do.

## 7. Licensing

You must have the right to submit your contribution under this project's
licence (GPL-3.0). The pull request template asks you to confirm this.

## What this policy does not promise

- It does not promise that no LLM was used. The project does not label LLM use
  per commit, and it makes no claim about commits from the early period.
- It does not treat the absence of a tag or a note as proof of anything.
- It promises that a human reviewed and takes responsibility for every merged
  change, and that behaviour is checked by tests.

# Policy Justification

- **No ban, no detection.** Reviewed LLM-assisted code can't be told apart from
  hand-written code, and the line between "assisted" and "used" is too blurry
  for a hard rule.
- **Disclosure doesn't fix it.** It relies on honesty alone, and in a community
  hostile to LLM use it penalises the people who are candid.
- **A person is responsible.** Contributors self-review, then a maintainer
  reviews, and maintainer approval is the sign-off, so no sign-off tag is
  needed.
- **The one checkable rule is no tool-added trailers in commits.** The tags
  advertise the tool, and they show an agent committed without contributor
  review.
- **That rule is a cheap filter, nothing more.** A careless contributor can
  still remove the tag. However, a tool-added trailer is a strong sign of a
  careless contributor.
- **Rules live in documents and CI, not git history,** so they can change later
  if behaviour does.
- **The policy admits its history:** early LLM use was reshaped by hand until it
  couldn't be separated out, and practice has shifted since.

# Changes to this Policy

Rules in this file can be changed at any time by the maintainer.

# LLM Usage in Documentation

LLMs are heavily used in the project's documentation. The documentation is
reviewed just as code would be.