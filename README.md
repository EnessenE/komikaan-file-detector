### The komikaan file detector
This service is responsible for checking if GTFS schedules/files have been updated since the last time we imported them. Incase these weren't it notifies a harvester to start an import.

Part of the overal komikaan.nl project, for more info see: [komikaan, the main repo](https://github.com/EnessenE/komikaan).

### Yearly GTFS feeds
Use `CUR_YEAR` in a supplier URL for the current UTC year. For example, in 2027 the detector polls `GTFS_OP_CUR_YEAR_obb.zip` as `GTFS_OP_2027_obb.zip` and sends that same URL to the harvester. The placeholder is case-sensitive and is resolved on each poll. Fixed years are left unchanged.
