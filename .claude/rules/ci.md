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
- Least privilege: the CI token gets only the permissions a job needs.
- External tools: fixed version, checksum verified.
- Test results kept as an artifact.
