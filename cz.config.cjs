module.exports = {
  types: [
    { value: "feat", name: "feat:     A new feature" },
    { value: "fix", name: "fix:      A bug fix" },
    { value: "docs", name: "docs:     Documentation only changes" },
    { value: "refactor", name: "refactor: Code change that neither fixes a bug nor adds a feature" },
    { value: "test", name: "test:     Adding missing tests or correcting existing tests" },
    { value: "chore", name: "chore:    Other changes that don't modify src or test files" },
    { value: "build", name: "build:    Changes that affect the build system or dependencies" },
    { value: "ci", name: "ci:       Changes to CI configuration files and scripts" }
  ],
  scopes: ["web", "api", "infra", "auth", "db", "docs"],
  allowCustomScopes: true,
  allowEmptyScopes: true,
};
