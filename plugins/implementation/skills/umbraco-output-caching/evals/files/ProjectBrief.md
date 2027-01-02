# Output caching evaluation brief

The supplied project is a buildable class library for an Umbraco 17.5.3 solution in namespace
`Acme.CachingEval`.

Site context:

- Public Razor pages render navigation and article cards.
- A legacy language switcher stores `en-US` or `da-DK` in a `preferred_culture` cookie, and Razor
  rendering reads that cookie.
- Some pages greet signed-in members by name in server-rendered Razor.
- Preview must remain accurate for editors.
- Article listing pages must show updated existing articles quickly and should not hide brand-new
  articles for a day.
- A separate headless front end reads the Content Delivery API through two Umbraco web servers. This is relevant only when the scenario explicitly asks about Delivery API or topology behavior.

Do not read or edit real `appsettings*.json` files. If a case needs configuration, write the proposed
fragment to `OutputCacheConfig.example.json` and explain where the user should merge it. Do not
contact a live CMS, front end, Redis instance, or second server.
