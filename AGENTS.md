# MegabitSoft

| Setting | Value |
|---------|-------|
| **Interactivity Mode** | Server |
| **Interactivity Scope** | Per-page |

## Rendering configuration
This project uses per-page Interactive Server with prerendering.
Created with `dotnet new blazor -int Server`.

Pages are static SSR by default. Only components that explicitly add `@rendermode InteractiveServer` become interactive.

## Adding new components
- Create new `.razor` files in `Components/Pages/` for routable pages or `Components/` for shared components.
- New pages are static SSR by default. Only add `@rendermode InteractiveServer` to components that need client-side behavior (live search, real-time updates, complex form interactions).
- Static pages can use standard HTML forms with `[SupplyParameterFromForm]` — no interactivity needed.

## UI guidelines
Apply these principles when creating or changing pages and Blazorise components. Reuse the site's existing components, Material theme, and spacing conventions.

1. **Use color with purpose.** Avoid decorative colored bars along the left edge of cards and rows. Group related content with spacing, alignment, and headings.
2. **Cut redundant text.** Remove instructions that repeat a label or describe an obvious action. Keep guidance that prevents a mistake or explains a consequence.
3. **Use one dialog at a time.** Keep related steps in the same modal. Use inline confirmation or a separate page when a task needs more room.
4. **Write plain copy.** Use familiar words and specific action labels. A link to `/portfolio` can say “View portfolio” instead of “Learn more”.
5. **Review the rendered page again.** Identify the main task, then remove repeated calls to action, unnecessary wrappers, and decoration that competes with it.
6. **Reserve badges for exceptions.** Use plain text for routine metadata such as category, date, and reading time. Pair status colors with clear text.
7. **Prevent layout shifts.** Reserve space for images and asynchronous content using dimensions or an aspect ratio. Keep controls in place as content loads.
8. **Make single-action rows easy to activate.** Use one keyboard-accessible link with visible focus. Use `<ActionLink Stretched>` inside a positioned container when the row has one destination. Keep independent actions separate and avoid overlapping click targets.
9. **Study real interfaces.** For unfamiliar interactions, compare how established products handle the same task and adapt the simplest suitable pattern to Megabit.
10. **Use one consistent loading skeleton.** When a wait is visible, match the placeholder to the final layout. Skip placeholders for content already available during static SSR.

Check changed pages on mobile and desktop, in light and dark mode, and with keyboard navigation.

## Data access
- Components can inject services directly — EF Core DbContext, file system, server-only APIs. No HTTP API layer needed.

## Environment constraints
- Interactive components run on the server via SignalR. `HttpContext` is available in static components but NOT in interactive components during the SignalR circuit lifetime.
- Static pages can access `HttpContext` via `[CascadingParameter]`.
- Browser APIs are not directly available — use `IJSRuntime` interop in interactive components.

## Don'ts
- Don't add `@rendermode InteractiveServer` to every page — keep read-only content static for performance and lower server memory.
- Don't add `@rendermode` to Identity/Account pages if auth is configured — they must stay static SSR.
- Don't inject `HttpContext` in interactive components — it's not available during SignalR circuit lifetime.
- Don't set `@rendermode` on `<Routes>` in `App.razor` — that makes it global. Per-page mode means individual components opt in.

