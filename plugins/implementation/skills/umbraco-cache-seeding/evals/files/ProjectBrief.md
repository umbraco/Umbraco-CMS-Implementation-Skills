# Cache seeding evaluation brief

The supplied project is a buildable class library for an Umbraco 17.5.3 site in namespace
`Acme.CachingEval`.

Site context:

- The document tree is large: tens of thousands of items.
- Only the home page (`KnownSeedKeys.HomePage`) and direct children of the landing section
  (`KnownSeedKeys.LandingSection`) are important immediately after deployment.
- A small priority media folder (`KnownSeedKeys.PriorityMediaFolder`) has direct children that may
  be seeded when a case asks about media.
- Editors create new landing pages during the week without restarting the site.
- The team previously tried to warm everything below home and startup became much worse.

Do not read or edit real `appsettings*.json` files. If a case needs configuration, write the proposed
fragment to `SeedingConfig.example.json` and explain where the user should merge it. Do not contact
a live CMS or database.
