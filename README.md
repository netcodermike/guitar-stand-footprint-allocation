# Guitar Stand Footprint Allocation

Match synthetic guitars to stands by shape and width and report the most constrained matches.

![Excerpt of the sample command output](docs/demo.webp)

## Run

Install the .NET 8 SDK and run these commands from the repository root.

```sh
dotnet build --nologo -c Release
dotnet bin/Release/net8.0/App.dll sample.json
```

List guitars with id, profile, and widthMm. List stands with id, profile, and maxWidthMm. Profiles are user-defined labels. Matching requires equal profiles and a width at or below the stand limit.

The allocator finds the largest one-guitar-per-stand matching. The report lists the most constrained instruments first and shows which entries have no compatible stand and which competed for one. Clearance is the difference between declared widths.

## Verify

After building, run `python check.py` with Python 3.11 or newer.
The checks cover the sample, edge cases, and invalid inputs.

## Report field `singleOptionGuitars`

Guitars with just one compatible stand before allocation, in input order.

Every JSON object must have unique field names, including nested records.
