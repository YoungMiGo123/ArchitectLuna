# Equipment rental: no double bookings

An item is rented out by the day. `noOverlap` on `Rental` keeps two rentals of the same item off the same
day, without a line of database code:

```yaml
noOverlap: { from: FirstDay, to: LastDay, per: ItemId, endTaken: true }
```

- `POST /api/v1/rentals` or `PUT /api/v1/rentals/{id}` for days another rental of that item already has
  answers **409**, naming the rental in the way. A `LastDay` before `FirstDay` answers 400.
- `endTaken: true`: whole days, so a rental until the 5th takes the 5th, and the next can start on the 6th.
  Leave it out for times (`DateTimeOffset`), where one booking can end at 10:00 and the next start then.
- Many requests at once for the same days: exactly one gets the item. The migration adds a PostgreSQL
  exclusion constraint (`EX_Rentals_NoOverlapEndTaken`); with rows that already overlap it stops with a
  message and changes nothing.
- A deleted rental (`softDelete`) frees its days.
- `GET /api/v1/rentals?itemId=...` lists one item's rentals (every link is a filter on the list).

```bash
architect-luna apply samples/equipment-rental/solution.yaml
dotnet run --project EquipmentRental/src/EquipmentRental.AppHost   # PostgreSQL in Docker, the migrations, the API
```
