# Generated samples

Output of `architect-luna apply`, kept here to show what the tool produces. Don't edit it by hand;
the specs it comes from are in [`samples/`](../samples/).

| Solution | Spec |
|---|---|
| `CatalogService` | [`samples/catalog/solution.yaml`](../samples/catalog/solution.yaml) |

Refresh it from the repo root:

```bash
rm -rf generated-samples/CatalogService
architect-luna apply samples/catalog/solution.yaml --output generated-samples
```
