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

We built the website with .NET 10, Blazor, and our own Blazorise components. It follows your device’s light or dark appearance.

## Where to find things

The [Components](Components) folder contains the website.

- [Pages](Components/Pages) holds the main pages, with separate folders for the blog, legal documents, and error pages.
- [Layout](Components/Layout) contains the site header, navigation, and footer.
- [Sections](Components/Sections) contains blocks such as product lists, customer stories, and case studies.
- [Shared](Components/Shared) holds smaller pieces such as page introductions and links.

Each [blog post](Components/Pages/Blog/Posts) keeps its story, title, date, and preview together. To add a story, copy an existing post, update its details and URL, then add it to the [blog index](Components/Pages/Blog/BlogIndex.razor) and [sitemap](wwwroot/sitemap.xml).

## Preview the website

With the .NET 10 SDK installed, open a terminal in the project folder and run `dotnet run`. Then visit [localhost:5252](http://localhost:5252) in your browser.

Press `Ctrl+C` in the terminal to stop the preview.

## Copyright

© 2026 Megabit d.o.o. The website, Megabit branding, and original illustrations belong to Megabit d.o.o. Third-party logos and materials belong to their respective owners.
