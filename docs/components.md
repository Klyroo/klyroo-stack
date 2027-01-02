# Components

186 components in 9 libraries. A card opens the page of the component on the site of its library, with the live examples above their code, then its parameters, events and slots. Each library also has its own index: [Klyroo.UI](https://ui.klyroo.xyz/components/), [Klyroo.Table](https://table.klyroo.xyz/components/), [Klyroo.Form](https://form.klyroo.xyz/components/), [Klyroo.Dashboard](https://dashboard.klyroo.xyz/components/), [Klyroo.Display](https://display.klyroo.xyz/components/), [Klyroo.Spreadsheet](https://spreadsheet.klyroo.xyz/components/), [Klyroo.Charts](https://charts.klyroo.xyz/components/), [Klyroo.Guides](https://guides.klyroo.xyz/components/), [Klyroo.Agent](https://agent.klyroo.xyz/components/).

## Klyroo.UI: Elements

- [Button](https://ui.klyroo.xyz/components/button/)\
  A button, or a link styled as one, in every color and variant.
- [CopyButton](https://ui.klyroo.xyz/components/copy-button/)\
  A button that copies a text, shows a check mark for two seconds and announces the copy to a screen reader.
- [Badge](https://ui.klyroo.xyz/components/badge/)\
  A short label for a status, a count or a category.
- [Avatar](https://ui.klyroo.xyz/components/avatar/)\
  An image of a person, falling back to initials when there is none or it fails to load.
- [Card](https://ui.klyroo.xyz/components/card/)\
  A surface grouping a header, a body and a footer.
- [Alert](https://ui.klyroo.xyz/components/alert/)\
  A callout that draws attention to a message.
- [Kbd](https://ui.klyroo.xyz/components/kbd/)\
  A keyboard key or shortcut, in four variants and five sizes.
- [Separator](https://ui.klyroo.xyz/components/separator/)\
  A line between sections, optionally with a label or an icon, horizontal or vertical.
- [Skeleton](https://ui.klyroo.xyz/components/skeleton/)\
  A pulsing placeholder for content that is loading.
- [Spinner](https://ui.klyroo.xyz/components/spinner/)\
  A spinning icon for a short wait of unknown length, with an optional text.
- [InfiniteScroll](https://ui.klyroo.xyz/components/infinite-scroll/)\
  A sentinel that asks for the next items when it comes into view, with a button and a link for keyboards, screen readers and pages without .NET.
- [Chip](https://ui.klyroo.xyz/components/chip/)\
  A small dot or count placed on a corner of another element.
- [Link](https://ui.klyroo.xyz/components/link/)\
  An anchor that knows whether it points at the current page and says so with aria-current.
- [Icon](https://ui.klyroo.xyz/components/icon/)\
  Any Iconify icon by name (i-ph-house, mdi:home, a bare Lucide name), bundled into the app at build time, with the Lucide icons that components use built in.
- [Container](https://ui.klyroo.xyz/components/container/)\
  A centered wrapper with a maximum width and responsive padding.
- [Progress](https://ui.klyroo.xyz/components/progress/)\
  A determinate or indeterminate progress bar, with optional step labels.
- [Banner](https://ui.klyroo.xyz/components/banner/)\
  An announcement bar.
- [Empty](https://ui.klyroo.xyz/components/empty/)\
  An empty state with an icon, a title, a description and actions.
- [User](https://ui.klyroo.xyz/components/user/)\
  An avatar with a name and a description, optionally a link.
- [AvatarGroup](https://ui.klyroo.xyz/components/avatar-group/)\
  A stack of avatars with a +N avatar for the overflow.
- [Image](https://ui.klyroo.xyz/components/image/)\
  An img with the width, height, srcset, sizes and loading a provider fills in.
- [FieldGroup](https://ui.klyroo.xyz/components/field-group/)\
  Attaches buttons and fields to each other: the children lose the inner radii, with CSS only.

## Klyroo.UI: Form

- [Input](https://ui.klyroo.xyz/components/input/)\
  A single-line text field.
- [Textarea](https://ui.klyroo.xyz/components/textarea/)\
  A multi-line text field that can grow with its content.
- [Checkbox](https://ui.klyroo.xyz/components/checkbox/)\
  A native checkbox with a label and a description.
- [Switch](https://ui.klyroo.xyz/components/switch/)\
  An on/off toggle built on a native checkbox, correct even without interactivity.
- [RadioGroup](https://ui.klyroo.xyz/components/radio-group/)\
  A set of native radio buttons in a fieldset.
- [Select](https://ui.klyroo.xyz/components/select/)\
  A select-only combobox with keyboard navigation and typeahead; it posts through a hidden input.
- [FormField](https://ui.klyroo.xyz/components/form-field/)\
  Label, description, hint and validation message wired to the control inside.
- [Calendar](https://ui.klyroo.xyz/components/calendar/)\
  A month grid following the WAI-ARIA date picker pattern: arrow keys, Page Up/Down, Home and End, in single, multiple or range mode.
- [InputDate](https://ui.klyroo.xyz/components/input-date/)\
  A date field typed in segments with a calendar popover.
- [DateRangePicker](https://ui.klyroo.xyz/components/date-range-picker/)\
  A field for a period: two typed dates, a calendar and ready-made periods.
- [InputTime](https://ui.klyroo.xyz/components/input-time/)\
  A time field made of spinbutton segments, with a 12 or 24 hour clock taken from the culture.
- [ColorPicker](https://ui.klyroo.xyz/components/color-picker/)\
  A saturation and brightness area, a hue slider and a hex field.
- [FileUpload](https://ui.klyroo.xyz/components/file-upload/)\
  A drop zone around a native file input, with a file list, remove buttons and size, count and type limits.
- [SelectMenu](https://ui.klyroo.xyz/components/select-menu/)\
  A select with a filter field inside its list, for one or several values.
- [InputMenu](https://ui.klyroo.xyz/components/input-menu/)\
  A text field with a list of suggestions: free text, or restricted to the suggestions.
- [InputNumber](https://ui.klyroo.xyz/components/input-number/)\
  A numeric field with increment and decrement buttons, formatted for a culture.
- [InputTags](https://ui.klyroo.xyz/components/input-tags/)\
  A field that turns typed values into removable tags; each tag posts as its own entry.
- [PinInput](https://ui.klyroo.xyz/components/pin-input/)\
  One box per character, with auto-advance and paste support.
- [Slider](https://ui.klyroo.xyz/components/slider/)\
  A native range input for one value, or two thumbs for a range.
- [CheckboxGroup](https://ui.klyroo.xyz/components/checkbox-group/)\
  A fieldset of native checkboxes bound to a list of values.
- [Toggle](https://ui.klyroo.xyz/components/toggle/)\
  A button that stays pressed.
- [ToggleGroup](https://ui.klyroo.xyz/components/toggle-group/)\
  Toggle buttons where one or several can be pressed, with arrow key navigation.
- [Listbox](https://ui.klyroo.xyz/components/listbox/)\
  An always visible list of options for one or several values, with typeahead.
- [InputRating](https://ui.klyroo.xyz/components/input-rating/)\
  A star rating built on radio buttons, with an optional half step and a read-only display.
- [Form](https://ui.klyroo.xyz/components/form/)\
  A thin wrapper over EditForm: validation summary and a busy state while submitting.

## Klyroo.UI: Overlay

- [Modal](https://ui.klyroo.xyz/components/modal/)\
  A native modal dialog: the page becomes inert and focus stays inside.
- [Popover](https://ui.klyroo.xyz/components/popover/)\
  A non-modal panel anchored to a button.
- [Tooltip](https://ui.klyroo.xyz/components/tooltip/)\
  A short hint shown on hover and keyboard focus.
- [DropdownMenu](https://ui.klyroo.xyz/components/dropdown-menu/)\
  A menu of actions and links, navigable with the keyboard.
- [Toast](https://ui.klyroo.xyz/components/toast/)\
  Brief notifications, raised from .NET through IKlyToastService.
- [Drawer](https://ui.klyroo.xyz/components/drawer/)\
  A sheet docked to the bottom, top, left or right edge, on the native modal dialog.
- [Slideover](https://ui.klyroo.xyz/components/slideover/)\
  A full-height panel that slides in from any edge, for details and forms.
- [ContextMenu](https://ui.klyroo.xyz/components/context-menu/)\
  A menu opened at the pointer by right click, long press, Shift+F10 or the ContextMenu key.
- [CommandPalette](https://ui.klyroo.xyz/components/command-palette/)\
  A searchable list of commands, filtered in the browser as you type.
- [ColorModeButton](https://ui.klyroo.xyz/components/color-mode-button/)\
  A button that switches between light and dark.
- [ColorModeSwitch](https://ui.klyroo.xyz/components/color-mode-switch/)\
  A switch that is on in dark mode.
- [ColorModeSelect](https://ui.klyroo.xyz/components/color-mode-select/)\
  A select of System, Light and Dark.
- [ColorModeAvatar](https://ui.klyroo.xyz/components/color-mode-avatar/)\
  An avatar with one image per color mode.
- [ColorModeImage](https://ui.klyroo.xyz/components/color-mode-image/)\
  An image with one source per color mode.

## Klyroo.UI: Navigation

- [Tabs](https://ui.klyroo.xyz/components/tabs/)\
  WAI-ARIA tabs with automatic activation.
- [Accordion](https://ui.klyroo.xyz/components/accordion/)\
  Stacked headings that reveal their section.
- [Breadcrumb](https://ui.klyroo.xyz/components/breadcrumb/)\
  The path to the current page, as a nav landmark with an ordered list.
- [Pagination](https://ui.klyroo.xyz/components/pagination/)\
  Page links or buttons with ellipses, siblings and first/last controls.
- [Stepper](https://ui.klyroo.xyz/components/stepper/)\
  Steps of a process with a current and completed state.
- [Timeline](https://ui.klyroo.xyz/components/timeline/)\
  A chronological list of events.
- [NavigationMenu](https://ui.klyroo.xyz/components/navigation-menu/)\
  Links with an active state taken from the address; sub-items open in a panel or a collapsible group.
- [Collapsible](https://ui.klyroo.xyz/components/collapsible/)\
  A button that shows or hides a region, handled in the browser.
- [Tree](https://ui.klyroo.xyz/components/tree/)\
  A WAI-ARIA tree view with arrow-key navigation and optional selection.
- [Marquee](https://ui.klyroo.xyz/components/marquee/)\
  Content that scrolls endlessly; pure CSS, paused on hover and by reduced-motion preferences.
- [ScrollArea](https://ui.klyroo.xyz/components/scroll-area/)\
  A styled scroll container that stays reachable with the keyboard.
- [Splitter](https://ui.klyroo.xyz/components/splitter/)\
  Resizable panels, with the mouse or the arrow keys.
- [ContentNavigation](https://ui.klyroo.xyz/components/content-navigation/)\
  The navigation of a documentation site: a tree of pages with collapsible groups, icons and badges.
- [ContentSearch](https://ui.klyroo.xyz/components/content-search/)\
  A documentation search: a command palette in a modal over a list of pages and their headings, opened by a shortcut.
- [ContentSearchButton](https://ui.klyroo.xyz/components/content-search-button/)\
  A button that opens the search and shows its shortcut.
- [ContentSurround](https://ui.klyroo.xyz/components/content-surround/)\
  Links to the previous and the next page, with their titles and descriptions.
- [ContentToc](https://ui.klyroo.xyz/components/content-toc/)\
  A table of contents that follows the heading being read, and collapses behind its title on small screens.

## Klyroo.UI: Data

- [Table](https://ui.klyroo.xyz/components/table/)\
  A data table with sortable columns.
- [Scheduler](https://ui.klyroo.xyz/components/scheduler/)\
  A calendar of your events by month, week or day, or as a list.
- [Carousel](https://ui.klyroo.xyz/components/carousel/)\
  Slides in a scroll-snap viewport with previous and next buttons, a slide picker and optional autoplay that can be paused.

## Klyroo.UI: Blocks

- [Heading](https://ui.klyroo.xyz/components/heading/)\
  A section heading with a count.
- [Text](https://ui.klyroo.xyz/components/text/)\
  Paragraphs, a quote, clamped text.
- [Stat](https://ui.klyroo.xyz/components/stat/)\
  A number with a delta and a sparkline.
- [StatGroup](https://ui.klyroo.xyz/components/stat-group/)\
  Small metrics side by side.
- [Facts](https://ui.klyroo.xyz/components/facts/)\
  Label and value rows.
- [Breakdown](https://ui.klyroo.xyz/components/breakdown/)\
  Amounts with subtotals and a total.
- [Diff](https://ui.klyroo.xyz/components/diff/)\
  Before and after values.
- [RecordList](https://ui.klyroo.xyz/components/record-list/)\
  Entity rows with a trailing value.
- [List](https://ui.klyroo.xyz/components/list/)\
  Plain, stepped or checked items.
- [DateTile](https://ui.klyroo.xyz/components/date-tile/)\
  A calendar tile.
- [Meter](https://ui.klyroo.xyz/components/meter/)\
  A gauge: bar, ring or scale.
- [ImageGallery](https://ui.klyroo.xyz/components/image-gallery/)\
  A grid of images.

## Klyroo.UI: Layout

- [App](https://ui.klyroo.xyz/components/app/)\
  The root wrapper of an app: renders the toaster, resolves the locale and sets language and direction, and cascades global class overrides.
- [Header](https://ui.klyroo.xyz/components/header/)\
  A site header with a title, links, actions and a mobile menu that opens in a slideover.
- [Footer](https://ui.klyroo.xyz/components/footer/)\
  A site footer with top and bottom areas and left, center and right slots.
- [FooterColumns](https://ui.klyroo.xyz/components/footer-columns/)\
  Columns of links under headings, for the top of a footer.
- [Main](https://ui.klyroo.xyz/components/main/)\
  The main landmark, tall enough to keep the footer at the bottom of the screen.
- [SkipLink](https://ui.klyroo.xyz/components/skip-link/)\
  The first link of a page: hidden until it has the focus, it moves the focus to the main content.
- [Sidebar](https://ui.klyroo.xyz/components/sidebar/)\
  An app sidebar that collapses to icons, can be resized, and becomes an off-canvas panel on small screens.
- [Error](https://ui.klyroo.xyz/components/error/)\
  The content of an error page: status code, message and a way back.
- [LocaleSelect](https://ui.klyroo.xyz/components/locale-select/)\
  A select of locales that writes the ASP.NET Core culture cookie and reloads the page.
- [Theme](https://ui.klyroo.xyz/components/theme/)\
  Cascades Ui overrides to every component of a type below it, without touching each instance.
- [ThemeStyle](https://ui.klyroo.xyz/components/theme-style/)\
  Delivers the palettes configured in AddKlyrooUi to the page: the color variables and the rule of every extra semantic color.

## Klyroo.UI: Page

- [Page](https://ui.klyroo.xyz/components/page/)\
  A grid of up to three columns: optional left and right asides around the main content.
- [PageHeader](https://ui.klyroo.xyz/components/page-header/)\
  The top of a page: a headline, a title, a description and links.
- [PageHero](https://ui.klyroo.xyz/components/page-hero/)\
  A landing hero with a headline, a title, a description, links and an optional media slot.
- [PageSection](https://ui.klyroo.xyz/components/page-section/)\
  A marketing section with a headline, a title, a description, features, links and media.
- [PageFeature](https://ui.klyroo.xyz/components/page-feature/)\
  An icon, a title and a description, optionally one link over the whole feature.
- [PageGrid](https://ui.klyroo.xyz/components/page-grid/)\
  A responsive grid of two to four columns.
- [PageColumns](https://ui.klyroo.xyz/components/page-columns/)\
  Masonry-style CSS columns: items of different heights pack without gaps.
- [PageCard](https://ui.klyroo.xyz/components/page-card/)\
  A card with an icon, a title and a description, in four variants, optionally one link over the whole card.
- [PageCta](https://ui.klyroo.xyz/components/page-cta/)\
  A call to action band with a title, a description and links, in four variants.
- [PageLinks](https://ui.klyroo.xyz/components/page-links/)\
  A titled list of links that marks the current page with aria-current.
- [PageList](https://ui.klyroo.xyz/components/page-list/)\
  A vertical list with optional dividers, for stacks of users, posts or cards.
- [PageLogos](https://ui.klyroo.xyz/components/page-logos/)\
  A strip of logos, optionally scrolling as a marquee.
- [PageAnchors](https://ui.klyroo.xyz/components/page-anchors/)\
  A list of in-page anchors, typically the table of contents in a right column.
- [PageAside](https://ui.klyroo.xyz/components/page-aside/)\
  A sticky aside for page navigation, shown from the lg breakpoint.
- [PageBody](https://ui.klyroo.xyz/components/page-body/)\
  A wrapper that styles plain HTML content: headings, paragraphs, lists, code and quotes.
- [AuthForm](https://ui.klyroo.xyz/components/auth-form/)\
  A sign-in or sign-up form built from a description of its fields, with OAuth provider buttons, validation and a loading state.
- [PricingPlan](https://ui.klyroo.xyz/components/pricing-plan/)\
  A card for one plan: title, badge, price with an optional discount, feature list and a call to action.
- [PricingPlans](https://ui.klyroo.xyz/components/pricing-plans/)\
  A responsive group of plans, side by side or stacked.
- [PricingTable](https://ui.klyroo.xyz/components/pricing-table/)\
  A feature comparison across tiers: sticky header, check and minus icons with hidden text, tiers stacked on small screens.
- [BlogPost](https://ui.klyroo.xyz/components/blog-post/)\
  A post card with a cover image, a culture formatted date, a badge and authors.
- [BlogPosts](https://ui.klyroo.xyz/components/blog-posts/)\
  A responsive grid or a stacked list of blog posts.
- [ChangelogVersion](https://ui.klyroo.xyz/components/changelog-version/)\
  One release: version, date, badge, rich description and authors, with a timeline indicator.
- [ChangelogVersions](https://ui.klyroo.xyz/components/changelog-versions/)\
  The timeline that joins changelog versions with a line.

## Klyroo.UI: Dashboard

- [DashboardGroup](https://ui.klyroo.xyz/components/dashboard-group/)\
  The root of a dashboard: a sidebar and resizable panels in a row, with their sizes and collapsed state remembered under a storage key.
- [DashboardSidebar](https://ui.klyroo.xyz/components/dashboard-sidebar/)\
  A resizable sidebar that collapses to icons and becomes an off-canvas panel below the lg breakpoint.
- [DashboardSidebarCollapse](https://ui.klyroo.xyz/components/dashboard-sidebar-collapse/)\
  A button that collapses the sidebar to icons from the lg breakpoint up.
- [DashboardSidebarToggle](https://ui.klyroo.xyz/components/dashboard-sidebar-toggle/)\
  A button that opens the sidebar as an off-canvas panel below the lg breakpoint.
- [DashboardPanel](https://ui.klyroo.xyz/components/dashboard-panel/)\
  A column with a header, a scrollable body and a footer, optionally resizable between limits.
- [DashboardResizeHandle](https://ui.klyroo.xyz/components/dashboard-resize-handle/)\
  A separator that resizes the panel before it with the mouse or the keyboard.
- [DashboardNavbar](https://ui.klyroo.xyz/components/dashboard-navbar/)\
  The top bar of a panel: sidebar toggle, title, and left, center and right areas.
- [DashboardToolbar](https://ui.klyroo.xyz/components/dashboard-toolbar/)\
  A secondary bar under a navbar, for filters and bulk actions.
- [DashboardSearch](https://ui.klyroo.xyz/components/dashboard-search/)\
  A command palette in a modal, opened by a shortcut (Ctrl or Cmd plus K by default).
- [DashboardSearchButton](https://ui.klyroo.xyz/components/dashboard-search-button/)\
  A button that opens the search and shows its shortcut.

## Klyroo.UI: Chat

- [ChatMessage](https://ui.klyroo.xyz/components/chat-message/)\
  One message of a conversation, with an avatar, a surface, a header, attachments and actions.
- [ChatMessages](https://ui.klyroo.xyz/components/chat-messages/)\
  The log of a conversation.
- [ChatPrompt](https://ui.klyroo.xyz/components/chat-prompt/)\
  A message form with a textarea that grows with its text.
- [ChatPromptSubmit](https://ui.klyroo.xyz/components/chat-prompt-submit/)\
  The prompt's button: send, stop while the answer is on its way, retry after an error.
- [ChatPalette](https://ui.klyroo.xyz/components/chat-palette/)\
  A full chat panel: messages that take the room that is left, and a prompt pinned under them.
- [ChatAttachment](https://ui.klyroo.xyz/components/chat-attachment/)\
  A file as a chip: an icon or an image preview, its name and size, and a remove button.
- [ChatReasoning](https://ui.klyroo.xyz/components/chat-reasoning/)\
  The model's thinking as a collapsible block.
- [ChatShimmer](https://ui.klyroo.xyz/components/chat-shimmer/)\
  Text with a sweeping highlight, for loading states.
- [ChatTool](https://ui.klyroo.xyz/components/chat-tool/)\
  A tool call of the assistant: its name, whether it runs or failed, and optionally its input and output in a collapsible part.

## Klyroo.UI: Editor

- [Editor](https://ui.klyroo.xyz/components/editor/)\
  A rich text editor built on TipTap.
- [EditorToolbar](https://ui.klyroo.xyz/components/editor-toolbar/)\
  Formatting buttons for the editor, fixed above the text or floating over a selection, with pressed states that follow the cursor.
- [EditorDragHandle](https://ui.klyroo.xyz/components/editor-drag-handle/)\
  A handle beside the block under the pointer that drags it to a new place.
- [EditorSuggestionMenu](https://ui.klyroo.xyz/components/editor-suggestion-menu/)\
  A slash menu that inserts blocks and formats.
- [EditorMentionMenu](https://ui.klyroo.xyz/components/editor-mention-menu/)\
  An @ menu that inserts a mention from a list of items.
- [EditorEmojiMenu](https://ui.klyroo.xyz/components/editor-emoji-menu/)\
  A colon menu that inserts an emoji.

## Klyroo.Table

- [DataList](https://table.klyroo.xyz/components/data-list/)\
  A table of rows loaded in memory, from a provider or from a database query (a Queryable, run asynchronously by the Klyroo.Table.EntityFrameworkCore adapter), with search, sortable columns, pagination, a result count, loading, empty and error states, and its state in the URL.
- [DataListFilters](https://table.klyroo.xyz/components/data-list-filters/)\
  Filters of a data list: filter tags with an editor in a popover, the Add filter menu, Clear filters, text, option, yes / no, number and date filters, in Live or Submit mode.
- [DataListFilterPanel](https://table.klyroo.xyz/components/data-list-filter-panel/)\
  Every filter of a data list as a collapsible section, as a sidebar or in a slideover on a phone, with the same editors, limits and history as the filter tags.
- [DataListFacets](https://table.klyroo.xyz/components/data-list-facets/)\
  Counts next to the options of a filter (facets) and option filters that load their options from a remote source.
- [DataListSelection](https://table.klyroo.xyz/components/data-list-selection/)\
  Row selection, a bar of bulk actions with an every-result scope and a toolbar menu of actions, for a list in memory and for a provider.
- [DataListCursor](https://table.klyroo.xyz/components/data-list-cursor/)\
  Keyset cursor paging with an infinite loader (automatic scroll sentinel or manual Load more, inline retry on error, link fallback in static SSR) and opt-in row virtualization.
- [DataListColumns](https://table.klyroo.xyz/components/data-list-columns/)\
  The column panel of a data list: show or hide columns, show or hide them all, reorder by dragging or with buttons, pin to either edge, resize by pointer or keyboard, and remember it all in a cookie that the server reads at the first paint.
- [DataListEditing](https://table.klyroo.xyz/components/data-list-editing/)\
  A table that works like a spreadsheet: cells or whole rows edited in place (EditMode on KlyDataListTable, Editable on a typed column) with checks and a commit handler, and a row of filter fields under the header (FilterRow).
- [DataListExport](https://table.klyroo.xyz/components/data-list-export/)\
  Columns grouped under a shared header (KlyDataListColumnGroup), and the export of a list to a CSV file or an Excel workbook (KlyDataListExport) that keeps those groups as merged header rows.
- [DataListGrid](https://table.klyroo.xyz/components/data-list-grid/)\
  Grid layout of cards (KlyDataListGrid), layout switch between Table and Grid views (KlyDataListLayoutSwitch, synced with l=table|grid in the URL), compact phone summary rows (DataListRowSummary) with KlyDataListViewToggle, visual row grouping (DataListGroupBy and KlyDataListGroupHeader), hierarchical tree rows (DataListTree), footer totals and column aggregations (DataListSummaries), and a toolbar sort menu (KlyDataListSortMenu).
- [DataListEmpty](https://table.klyroo.xyz/components/data-list-empty/)\
  The empty state of a data list: a localized title and hint, an icon and room for actions.

## Klyroo.Form

- [FormEngine](https://form.klyroo.xyz/components/form-engine/)\
  Renders a form declared from a C# model with FormSchema.For&lt;TModel>: fields, rules, conditions, repeatable rows and steps, with a header, a stepper and the footer actions.
- [FormPage](https://form.klyroo.xyz/components/form-page/)\
  Renders a form whose fields are declared in sections as a page: a sidebar lists each section with its status (complete, pending, invalid or optional) and each section is a card.
- [FormFields](https://form.klyroo.xyz/components/form-fields/)\
  Draws one field of a typed form where you want it (KlyFormFieldView) or replaces the control of a field with your own markup (KlyFieldTemplate), while the library still draws the label, description, help and error.
- [FormErrorsAndGuard](https://form.klyroo.xyz/components/form-errors-and-guard/)\
  Lists the errors of a form and announces them (KlyFormErrorSummary), and blocks navigation while a form has unsaved changes (KlyFormNavigationGuard).
- [FormProvider](https://form.klyroo.xyz/components/form-provider/)\
  Hosts the forms opened from code with FormService (typed) and DynamicFormService (runtime), in a modal, a drawer or full screen.
- [DynamicForm](https://form.klyroo.xyz/components/dynamic-form/)\
  Renders a form that is plain data, a DynamicFormSchema of DynamicFieldSchema, for the cases where the fields are not known when you compile, such as a form stored as JSON.
- [DynamicFormPage](https://form.klyroo.xyz/components/dynamic-form-page/)\
  The page layout of a runtime form (KlyDynamicFormPage), a sidebar with the status of each section and one card per section, and KlyDynamicFieldView, which draws one field of a DynamicFormController by key where you want it.

## Klyroo.Dashboard

- [DashboardPage](https://dashboard.klyroo.xyz/components/dashboard-engine-page/)\
  The page and the grid of an analytical dashboard.
- [DashboardLayout](https://dashboard.klyroo.xyz/components/dashboard-engine-layout/)\
  A layout the user arranges: KlyDashboardGrid with a Layout, LayoutChanged and Editable places each block, wrapped in a KlyDashboardGridItem, on cells of the grid, and lets the user move and resize it with a pointer, the keyboard or step buttons.
- [DashboardCard](https://dashboard.klyroo.xyz/components/dashboard-engine-card/)\
  The base of every block (KlyDashboardCard): a card with a title, an optional menu (View as table, Download CSV, Expand), a footer and a phase drawn from the state of its Source.
- [DashboardStats](https://dashboard.klyroo.xyz/components/dashboard-engine-stats/)\
  Blocks for numbers: one metric with a change and a goal (KlyDashboardStat), several metrics in a block (KlyDashboardStats) and a value inside a range (KlyDashboardGauge).
- [DashboardCharts](https://dashboard.klyroo.xyz/components/dashboard-engine-charts/)\
  A chart of series by category (KlyDashboardChart: bars, lines, areas or a donut), any chart of Klyroo.Charts (KlyDashboardPlot) and a list of horizontal bars (KlyDashboardBars) with a funnel variant.
- [DashboardTable](https://dashboard.klyroo.xyz/components/dashboard-engine-table/)\
  A sortable table of rows of your own type (KlyDashboardTable&lt;TRow>) and a ranked list (KlyDashboardList) with a value, a percentage and a change per row.
- [DashboardAlerts](https://dashboard.klyroo.xyz/components/dashboard-engine-alerts/)\
  Blocks for what is happening: alerts ordered by severity (KlyDashboardAlerts), a timeline of events (KlyDashboardFeed) and a list of labeled values (KlyDashboardDetails).

## Klyroo.Display

- [CodeBlock](https://display.klyroo.xyz/components/code-block/)\
  A block of source code with a label, syntax highlighting and a copy button (KlyCodeBlock), and a value that stays masked until the user reveals it (KlySecretBlock).
- [FileList](https://display.klyroo.xyz/components/file-list/)\
  A list of files, each with an extension badge, its name, its size and its date (KlyFileList), and the overlay that previews them (KlyFilePreviewProvider, driven through FilePreviewService).
- [MediaPlayers](https://display.klyroo.xyz/components/media-players/)\
  An audio control bar (KlyAudioPlayer) and a video frame with a control bar (KlyVideoPlayer) that can restrict playback to a clip, to a number of plays and to a timeline that cannot be moved.

## Klyroo.Spreadsheet

- [SpreadsheetImport](https://spreadsheet.klyroo.xyz/components/spreadsheet-import/)\
  A wizard that imports a CSV, TSV, text, .xlsx or .xls file, or pasted rows, in five steps: file, columns, values, review and import (KlySpreadsheetImport).

## Klyroo.Charts

- [Chart](https://charts.klyroo.xyz/components/chart/)\
  A line, area, bar, scatter or donut chart drawn as SVG by the server, with a tooltip, a legend and a data table, on a category, time or number axis, with reference lines and bands.

## Klyroo.Guides

- [GuideProvider](https://guides.klyroo.xyz/components/guide-provider/)\
  Draws the step of the guide that runs: the page is dark except for the target, and a card explains it.
- [GuideChecklist](https://guides.klyroo.xyz/components/guide-checklist/)\
  A getting started card: the guides of the app with what is done, a progress bar and a button to start, continue or see each one again.
- [GuideBeacons](https://guides.klyroo.xyz/components/guide-beacons/)\
  A dot on what is new, that opens a text or starts a guide.

## Klyroo.Agent

- [AgentChat](https://agent.klyroo.xyz/components/agent-chat/)\
  A streaming chat for any Microsoft.Extensions.AI IChatClient (KlyAgentChat), drawn with the chat components of Klyroo.UI.
