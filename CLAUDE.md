# CLAUDE.md

## Git
- Git commit 訊息不要加 `Co-Authored-By` 行。
- Git commit 訊息使用 `git cz`（Conventional Commits）格式：`<type>(<scope>): <subject>`
  - 常用 type：`feat`、`fix`、`docs`、`style`、`refactor`、`perf`、`test`、`build`、`ci`、`chore`、`revert`
  - `scope` 必填，subject 用簡潔的說明
  - 範例：`feat(auth): 新增 JWT 登入驗證`
