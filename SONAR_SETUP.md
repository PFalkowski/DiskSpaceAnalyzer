# SonarCloud setup (one-time)

CI (build + test) and CodeQL run out of the box. SonarCloud analysis is **free for public
repositories** but needs a one-time link between this repo and SonarCloud. Until then the
`SonarCloud` workflow skips itself gracefully (it does not fail the build).

## Steps

1. Sign in at <https://sonarcloud.io> with your GitHub account.
2. **+ → Analyze new project**, then pick the `PFalkowski/DiskSpaceAnalyzer` repository.
   This creates a project with:
   - Organization key: `pfalkowski`
   - Project key: `PFalkowski_DiskSpaceAnalyzer`
   (These already match `.github/workflows/sonar.yml` — change the workflow if yours differ.)
3. In SonarCloud, set the project's **New Code** definition and, under
   *Administration → Analysis Method*, turn **off** "Automatic Analysis" (this repo uses the
   CI-based scanner instead).
4. Generate a token: SonarCloud **My Account → Security → Generate Token**.
5. Add it to GitHub: repo **Settings → Secrets and variables → Actions → New repository secret**
   - Name: `SONAR_TOKEN`
   - Value: the token from step 4.
6. Re-run the `SonarCloud` workflow (Actions tab → SonarCloud → Run workflow), or push a commit.

The Quality Gate badge in `README.md` starts working once the first analysis completes.

## Optional: Codecov

The CI workflow uploads coverage to Codecov on a best-effort basis. For public repos this works
tokenlessly; to make uploads reliable, add a `CODECOV_TOKEN` secret from
<https://app.codecov.io>. It never fails the build if missing.
