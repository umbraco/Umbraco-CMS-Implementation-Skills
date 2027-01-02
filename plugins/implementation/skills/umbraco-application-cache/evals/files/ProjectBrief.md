# Application cache evaluation brief

The supplied project is a buildable class library for an Umbraco 17.5.3 site in namespace
`Acme.CachingEval`.

Context that applies when a case mentions sites/languages:

- The public site keys are `main` and `shop`.
- Public cultures are `en-US` and `da-DK`.
- Supplier categories are supplied by the caller and are case-sensitive.
- External supplier data may change independently of Umbraco publishing.
- Topic labels are derived from published Umbraco article content.

The existing code builds, but its cache behavior is deliberately wrong. Replace or refactor it as
requested by the case. Do not contact a live CMS, supplier, or database.
