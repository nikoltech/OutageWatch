---
paths:
  - ".github/workflows/**"
  - "**/.gitlab-ci.yml"
  - "**/azure-pipelines*.yml"
  - "**/bitbucket-pipelines.yml"
  - "**/Jenkinsfile"
  - "**/buildspec*.yml"
  - "**/cloudbuild.y*ml"
  - ".circleci/**"
---

# CI

- CI runs the checks from `context/process/workflow.md` on every push and PR.
- Runs of one ref share a concurrency group; a newer pull request run cancels the older one, runs on the main branch finish.
- Least privilege: the CI token gets only the permissions a job needs.
- Logs of a public repository are public. A short or common secret value (a number, a word) is never a secret of its own: masking marks every match in other output and gives it away; join it with a longer value.
- External tools: fixed version, checksum verified.
- Actions are pinned to a full commit SHA, with the version in a comment.
- Test results kept as an artifact.
