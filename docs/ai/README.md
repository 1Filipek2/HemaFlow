# Použitie AI

| Dátum | Nástroj | Na čo | Konverzácia | Čo som prevzal / upravil |
| --- | --- | --- | --- | --- |
| 16. 12. 2026 | Claude Code (Opus 5.5) | unit testy doménovej vrstvy (T01–T33b, 143 testov) | [2026-12-16-claude-code-domain-tests.txt](2026-12-16-claude-code-domain-tests.txt) | testy som prevzal bez zmien, overil som build |
| 16. 12. 2026 | Claude Code (Opus 5.5) | ukážkové dáta pre databázu (DbSeed) | [2026-12-16-claude-code-db-seed.txt](2026-12-16-claude-code-db-seed.txt) | seed som prevzal bez zmien, overil som build, testy a dáta v databáze |
| 20. 12. 2026 | Claude Code (Opus 5.5) | unit testy triedenia, stránkovania, formátu krvnej skupiny a najbližšieho odberu (T23–T23f, T30c, 37 testov) | [2026-12-20-claude-code-api-tests.txt](2026-12-20-claude-code-api-tests.txt) | testy som prevzal bez zmien, build a všetkých 180 testov prešlo |
| 20. 12. 2026 | Claude Code (Opus 5.5) | unit testy importu darcov z CSV a vyradenia jednotky (T11–T11f, T16, T36, 37 testov) | [2026-12-20-claude-code-import-tests.txt](2026-12-20-claude-code-import-tests.txt) | testy som prevzal bez zmien; odhalili chybu pri zrušení importu, opravil som ju v `CsvReader` podľa návrhu Claude Code |
| 21. 12. 2026 | Claude Code (Opus 5.5) | unit testy účtov používateľov a kontroly rolí v službách (T37–T47, 26 testov) | [2026-12-21-claude-code-auth-tests.txt](2026-12-21-claude-code-auth-tests.txt) | testy som prevzal bez zmien, build a všetkých 243 testov prešlo |
| 22. 12. 2026 | Claude Code (Opus 5.6) | unit testy kontroly zastaranej verzie záznamu (T48–T52, 10 testov) | [2026-12-22-claude-code-version-tests.txt](2026-12-22-claude-code-version-tests.txt) | testy som prevzal bez zmien, build a všetkých 253 testov prešlo |