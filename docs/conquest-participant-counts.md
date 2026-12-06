# Conquest participant counts

`GET /players/{playerId}/stats/{activityId}` now includes a nullable `playerCount`
on each report (and on the `best` and `recent` reports). The existing Facet
projection flattens `ActivityReport.PlayerCount` into that field.

The crawler records positive, whole participant counts from Bungie activity
history. Full PGCR processing counts distinct membership IDs across all entries,
including private participants and players who left, so character switches and
rejoins do not add extra players. A missing count stays unknown; the number of
locally crawled public players is never used as a substitute.

The frontend uses completed reports with `playerCount == 1` for Solo and
`playerCount == 2` for Duo on the Conquest tab. A solo clear does not imply a duo
clear. This field describes the participants in the report; it does not certify
flawless runs or full runs from the beginning.

Apply the `AddActivityReportPlayerCount` EF migration before deploying the updated
API and crawler. It adds a nullable column without guessing historical counts or
automatically queuing a site-wide recrawl. Deploy the backend before the frontend
to make new badges available immediately for newly recorded reports.

Existing rows stay null until an operator runs the existing full-player recrawl
(`Player.NeedsFullCheck`) or full-PGCR crawl for those reports. A normal incremental
refresh stops at the previous crawl date, so it will not backfill all historical
counts. A newly encountered player's history can also fill a missing count on an
existing report. Decide the desired recrawl scope separately from this schema
migration; unknown reports receive no achievement badge.
