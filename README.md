# Megabit

This repository contains the website for [Megabit](https://megabitsoft.com/), a software company based in Dugopolje, Croatia. We started in 2010 building software for local businesses. Today we also make tools for developers around the world.

[![Megabit homepage showing the company logo and software illustration](docs/homepage.png)](https://megabitsoft.com/)

## Our products

- [Blazorise](https://blazorise.com/) helps developers build web apps with ready-made components such as forms, charts, and tables.
- [Mink](https://mink.biz/) helps Croatian businesses turn quotes into invoices, send eInvoices, and track payments.
- **Kasa** helps cashiers in shops and restaurants issue receipts, handle returns, and close shifts.

## Explore Megabit

Browse the [portfolio](https://megabitsoft.com/portfolio) for product screenshots and our work with Volosoft and Pebble. On the [company blog](https://megabitsoft.com/blog), we share how Blazorise grew from a personal project and why we built Mink and Kasa for Croatian businesses.

For custom development, Blazorise integration, or training, see [our services](https://megabitsoft.com/services) or [get in touch](https://megabitsoft.com/contact).

## How it’s built

We built the website with .NET 11, Blazor, and our own Blazorise components. It follows your device’s light or dark appearance.

## Where to find things

The [Components](Components) folder contains the website.

- [Pages](Components/Pages) holds the main pages, with separate folders for the blog, legal documents, and error pages.
- [Layout](Components/Layout) contains the site header, navigation, and footer.
- [Sections](Components/Sections) contains blocks such as product lists, customer stories, and case studies.
- [Shared](Components/Shared) holds smaller pieces such as page introductions and links.

## Publishing stories

Write posts in [MegabitSoft.Articles](https://github.com/stsrki/MegabitSoft.Articles). Its build produces a version file, an index and a ZIP of Markdown posts under `runtime/`. The [blog provider](Articles/BlogProvider.cs) loads the bundle and the [blog components](Components/Pages/Blog) render it with Blazorise. The listing, [RSS feed](https://megabitsoft.com/feed.rss) and [sitemap](https://megabitsoft.com/sitemap.xml) update together. Both `blog/` and `news/` posts appear under `/blog/`.

For local previews, keep the articles checkout beside this repository or set `Blog__LocalPath` to its location. In the articles checkout, run `npm ci` once and `npm run build:index` after edits. Development checks for a new bundle every five seconds. Reload [the blog](http://localhost:5252/blog) to see your changes. If the checkout is absent, the site reads from GitHub.

Production checks the public `master` branch every ten minutes. A failed refresh leaves the previous bundle in memory. For immediate updates, set `Blog__RuntimeRefreshSecret` on the website and use the same value for the articles repository’s `BLOG_REFRESH_SECRET` Actions secret. Set `BLOG_REFRESH_URL` to `https://megabitsoft.com/api/blog/refresh`. The endpoint stays disabled without a secret.

## Preview the website

With the .NET 11 SDK installed, open a terminal in the project folder and run `dotnet run`. Then visit [localhost:5252](http://localhost:5252) in your browser.

Press `Ctrl+C` in the terminal to stop the preview.

Run `dotnet test MegabitSoft.slnx` to check the blog against a temporary local bundle.

## Copyright

© 2026 Megabit d.o.o. The website, Megabit branding, and original illustrations belong to Megabit d.o.o. Third-party logos and materials belong to their respective owners.
