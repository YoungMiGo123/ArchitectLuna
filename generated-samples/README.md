# Generated samples

What `architect-luna` produces from the specs in [`samples/`](../samples/README.md), one folder per
solution, each with its own README on how to run it. Only `CatalogService` and `AutoWorkshop` (five rounds of changes, .NET 11) are committed. Make the
others with:

```bash
samples/regenerate.sh                  # all of them
samples/regenerate.sh clinic commerce  # only these
```

Don't edit these by hand: the script rewrites them, and `SampleGalleryTests` fail when committed
output no longer matches what the tool generates.
