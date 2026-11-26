# Local scratch and retained test resources

Read-only metadata review,2026-11-26. No scratch file, application volume or retained clean-install volume was deleted. The earlier cleanup rejection was not bypassed.

`artifacts/grype-db/grype-db-download3440044451/vulnerability.db` is3,648,778,240 bytes (about3.65 GB decimal). `git check-ignore` confirms exclusion. It is scratch left by a failed public archive transfer, not an authenticated/accepted security database. It must not be published or used to claim a scan passed.

Recommendation: after an owner decision on continuation/forensic value and applicable cleanup approval, remove only the exact reviewed task scratch directory. No deletion command or alternate cleanup mechanism was executed. New Trivy cache may also hold incomplete public downloads; it is separate from application volumes and needs its own review. Other scanner/artifact directory sizes were not measured here.

Fresh-install projects293f2983,f99faaff ande58297f9 are stopped; their uniquely named containers/volumes/images/configs remain for review. Only the final e58297f9 run is accepted as isolated success. Cleanup must match exact project ownership and preserve the main integrationhub database, broker and protocol secret/key/trust/data volumes. Resolved synthetic fixture credentials and encrypted test backups stay under ignored artifacts, never in publication assets.

Ephemeral backup/TLS/DNS fixtures clean only their exact labelled test containers and networks. This is distinct from persistent-volume/scratch deletion. No other project's container/image/volume was removed or pruned.

Additional read-only content inspection recognized the SQLite header and public advisory tables (providers, vulnerability_handles, packages). Header page count matches the actual file size; embedded metadata is schema 6.1.10,2026-11-26 06:22:34UTC. SQLite quick_check(1) returnedok in62.479 s with 16 MiB cache and 90 s deadline. This structural evidence does not verify upstream authenticity. The published SHA256 covers the compressed archive, not this raw file. One bounded official archive attempt failed the low-speed guard; small partial files remain ignored, with no new multi-gigabyte copy or validation bypass. See SECURITY_SCAN.md.
