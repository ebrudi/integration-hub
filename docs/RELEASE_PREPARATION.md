# Release preparation

Target: ebrudi/integration-hub. No repository creation or push has been performed.

Before release: run scripts/Start.ps1 and scripts/Test.ps1; inspect docs/TEST_REPORT.md and known limitations; choose a license; review secrets and generated screenshots; confirm repository visibility.

After explicit owner approval, create the GitHub repository using the connected GitHub capability or gh, set origin, and push the reviewed local history. Never rewrite the local history to fabricate project activity. Tag a release only after checks pass against the exact commit.
