# Common format models (brainstorm)

Part of the [XmlEssentials spec](README.md).

> **Brainstorm only. Not approved, not planned, not scheduled.**
> Nothing in this file is a decision or a commitment. It is not in the [PR plan](22-pr-plan.md) and adds no open question to [20](20-open-questions.md). Every type, package and member name below marked *proposed* does not exist. If any of it is taken up, it gets its own design spec and is judged on its merits then.

The question: should XmlEssentials ship ready-made models for common XML formats (RSS, podcast feeds, sitemaps, Atom, OPML and others), so a caller reads and writes them without writing classes of their own?

**Short answer:** yes for a small set of web publishing formats, in a separate package, and no for most of the others on the list. The biggest win per line of code is not the models at all but four value converters that every feed model needs and that callers write by hand today.

## Where things stand today

| What exists | Where | What it gives a caller |
| --- | --- | --- |
| `KnownNamespaces.Rss`, `.Podcast`, `.Sitemap`, `.Edmx`, `.Svg`, `.Soap11`, `.Soap12`, `.XmlSchema` | Runtime library, released | Prefix-to-URI sets for `XmlSerializerOptions.Namespaces`, so a written document declares the customary prefixes. Nothing for reading. |
| `XmlDocument.DiscoverNamespaces` | Runtime library | The prefixes of an existing document. |
| `PodcastRss`, `PodcastChannel`, `PodcastEpisode`, 10 more model classes and `PodcastNamespaces` | `CloudNimble.XmlEssentials.Tests/POCOs/Podcast/` (test only) | A model of one real feed (`Fixtures/captivate/whatsyourstorypod.rss`). |
| `PodcastDateConverter`, `PodcastCDataConverter` | `CloudNimble.XmlEssentials.Tests/Converters/` (test only) | RFC 822 dates; a child element written as CDATA. |
| `RssFeed`, `RssChannel`, `RssItem` | `CloudNimble.XmlEssentials.Samples/Models/Feeds/` | A minimal RSS sample. `PubDate` is a `string`, because there is no RFC 822 date support. |
| The XSD generator ([11](11-xsd-source-generation.md), **preview**) | Source generator | Types from a published schema, for formats that have one. |

So "out of the box" today means namespace URIs. Everything else is the caller's.

## What a caller writes today

The test POCOs are the honest measure. To read and write one podcast feed they needed:

| Piece | Lines (approx.) | Why it had to be written |
| --- | --- | --- |
| 13 model classes | about 760 with doc comments (the folder is 796 with `PodcastNamespaces`) | No models ship. |
| `PodcastNamespaces` | 35 | Repeats four URIs that `KnownNamespaces.Podcast` already holds, because `KnownNamespaces` is a dictionary and an attribute argument needs a `const string`. |
| `PodcastDateConverter` | 90 | RSS dates are RFC 822 (`Sat, 04 Oct 2025 15:00:00 -0400`). The library's `DateTimeOffset` reads `xs:dateTime` only ([02](02-xml-fidelity.md#lexical-rules-xsd-10-invariant)). |
| `PodcastCDataConverter` | 60 | `[XmlCData]` makes a member the content of its containing element ([09](09-object-mapping.md)). A child element whose text is CDATA (titles and HTML in nearly every hosted feed) needs a converter. |
| `[XmlPropertyOrder]` on every member | 1 per member | Reproduces one host's element order. |
| `bool Explicit` | 0, but fragile | Works for this feed (`true`/`false`). Older feeds are recalled to write `yes`/`no`/`clean`/`explicit` (unverified for this brainstorm; to be confirmed against fixtures), which the `bool` lexical rule rejects ([02](02-xml-fidelity.md#lexical-rules-xsd-10-invariant): `true`, `false`, `1`, `0`). |
| `string? Duration` | 0 | `itunes:duration` is seconds, `mm:ss` or `h:mm:ss`; no type reads all three. |
| `string? Locked`, `string? Type`, `string? Medium` | 0 | Enumerations with spellings (`yes`/`no`, `episodic`/`serial`) left as strings. |

Each of those is a place where two callers will get it wrong two different ways.

## Value by format

Columns: **Users** is who reaches for it from .NET; **Pain** is what a caller gets wrong without help; **Churn** is how often the format changes; **Schema** is whether a schema is published that the XSD generator could read. "Verified" means the schema URL was fetched for this brainstorm; "unverified" means it is from the format's own documentation and was not fetched.

| Format | Users | Pain without a model | Churn | Schema |
| --- | --- | --- | --- | --- |
| RSS 2.0 | Blog engines, CMSs, news apps, readers, podcast hosts | RFC 822 dates; CDATA; module namespaces (`content:encoded`, `dc:creator`, `atom:link`); [unnamed namespace matching](20-open-questions.md) (`dc:title` read into `title`) | Frozen since 2009 | None. The RSS Advisory Board publishes prose only. |
| Podcast RSS (iTunes + Podcasting 2.0) | Podcast hosts, apps, analytics, directories | All of RSS, plus `itunes:explicit` spellings, durations, nested `itunes:category`, `podcast:*` tags with attributes | **High.** Apple revises its tag documentation from time to time and Podcasting 2.0 adds tags in phases (cadence from recall, unverified) | None for either |
| Sitemaps (urlset, sitemapindex) | Every public ASP.NET site; SEO tooling | `lastmod` is `xs:date` **or** `xs:dateTime`; `changefreq` enum; 50,000-URL / 50 MB limits mean writing a stream, not a list | Frozen since 2008 | Yes: `sitemap.xsd`, `siteindex.xsd` (verified; `lastmod` is a union of `xsd:date` and `xsd:dateTime`) |
| Sitemap extensions (image, video, news, `xhtml:link` hreflang) | Media sites, news publishers, multilingual sites | Each its own namespace; video has many fields | Medium. The image schema (fetched) still lists `caption`, `geo_location`, `title` and `license`, which Google is recalled to have deprecated in 2022 (unverified) | Yes: Google publishes one per extension (image verified; video, news unverified) |
| Atom 1.0 (RFC 4287) | GitHub, YouTube and many blog feeds; AtomPub; OData v2 legacy | Text constructs (`type` is `text`, `html` or `xhtml`; xhtml is mixed content in a `div`); `xs:dateTime` dates (the library already reads these); links by `rel` | Frozen (RFC, 2005) | RELAX NG in the RFC's appendix, no XSD |
| OPML 2.0 | Podcast and feed-reader subscription import/export | Recursive `outline` with open-ended attributes; RFC 822 dates | Frozen | None |
| JUnit XML | CI tools, test reporters | Several dialects (Ant, Maven Surefire, Jenkins, pytest) disagree | De facto, drifting | None official; community XSDs (unverified) |
| GPX 1.1 | Fitness, mapping, outdoor apps | Straightforward once generated | Frozen (2004) | Yes, `gpx.xsd` (verified) |
| KML 2.2 | GIS | Very large schema, substitution groups | Frozen (OGC 2008) | Yes, OGC (unverified) |
| XLIFF 1.2 / 2.x | Localization tools | Two incompatible versions; inline markup is mixed content | Low | Yes, OASIS (unverified) |
| OData CSDL / EDMX | OData clients and servers | Deep semantics (annotations, vocabularies, inheritance), not just shape | Low | Yes, OASIS (unverified) |
| SVG | Graphics, icons | Huge vocabulary, CSS, mixed content; the meaning is rendering | Low | No normative XSD (DTD for 1.1, RELAX NG for 2) |
| MSBuild project files | Build tooling | Item and property names are arbitrary; the shape is open-ended | Low | `Microsoft.Build.xsd` ships with MSBuild, for IntelliSense only (unverified) |
| NuGet `.nuspec` | Packaging tools | Small | Low | `nuspec.xsd` in the NuGet client repo (unverified) |
| TRX (VSTest results) | .NET CI reporting | Large; Microsoft-specific | Low | `vstst.xsd` ships with Visual Studio (unverified) |

## Ranking and verdict

| Rank | Format | Verdict | Reason |
| --- | --- | --- | --- |
| 1 | RSS 2.0 + common modules | **Build** | Most-used XML format a web .NET app writes. Every caller hits RFC 822 dates and CDATA. Frozen, so a model never goes stale. |
| 2 | Sitemaps + index + image/video/news/hreflang | **Build** | Nearly every public site writes one, the spec is small and frozen, and the streaming writer (50,000 URLs) is where a hand-rolled list goes wrong. Write-mostly. |
| 3 | Podcast RSS (iTunes + Podcasting 2.0) | **Build, with a scope rule** | High demand and high pain, but high churn. Cover Apple's documented tags and the Podcasting 2.0 tags at "phase complete" status; everything else lands in extension data, not a model change. |
| 4 | Atom 1.0 | **Build** | Frozen RFC, common in the wild, and a feed reader needs both RSS and Atom. The xhtml text construct exercises the library's mixed content, which is a feature, not a cost. |
| 5 | OPML 2.0 | **Build, if 1 and 3 ship** | Tiny, frozen, and the natural companion of a podcast or feed-reader model (subscription lists). Not worth a package of its own. |
| 6 | JUnit XML | **Sample only** | No authoritative spec; any model picks a dialect and is wrong for the others. A sample shows how. |
| 7 | GPX 1.1, KML, XLIFF, TRX, `.nuspec` | **Don't build; document the XSD generator path** | Each has a published schema. A guide page ("generate GPX types from `gpx.xsd`") gives the same result with no maintenance, and doubles as a real-world test of the XSD generator. Stays preview-labelled with it. |
| — | OData CSDL / EDMX | **Don't build** | `Microsoft.OData.Edm` owns the semantics; a shape-only model would be a worse copy. `KnownNamespaces.Edmx` is enough. |
| — | SVG | **Don't build** | The DOM (`XmlDocument`, [06](06-api-dom.md)) is the right tool for a vocabulary this size whose meaning is rendering. `KnownNamespaces.Svg` is enough. |
| — | MSBuild project files | **Don't build** | Open-ended by design; MSBuild's own object model and the DOM serve it. A typed model cannot hold arbitrary item and property names usefully. |

## Building blocks before models

Four pieces carry most of the value and are useful outside any one format. They are independent of the models and could be judged on their own.

| Piece (*proposed*) | What it does | Formats that need it |
| --- | --- | --- |
| RFC 822 / RFC 1123 date converter for `DateTimeOffset` | Reads the RSS date form, with the documented real-world variants (two-digit year, named zones `GMT`/`UT`/`EST`…`PDT`/military letters, no day name); writes one canonical form (`ddd, dd MMM yyyy HH:mm:ss +hhmm`) | RSS, podcast, OPML |
| W3C datetime converter (date **or** dateTime) | Reads `YYYY-MM-DD` or a full `xs:dateTime`; the sitemap schema's union. Writes what the value holds | Sitemaps, Atom (dateTime only), news extension |
| Element-with-CDATA placement | Writes a child element's text as a CDATA section, reads text or CDATA. Today a converter ([09](09-object-mapping.md) puts `[XmlCData]` on content only) | RSS, podcast, Atom `html` content |
| `const` namespace URIs | The URIs of `KnownNamespaces` as constants usable in attribute arguments | Every model, and every caller who writes their own |

Where they live is the first [open question](#open-questions). A date parser in the runtime library would go through `XmlLexical` (the rule in `AGENTS.md`: typed values are parsed nowhere else) and become permanent released API in the Breakdance baseline. In a formats package it stays out of the core contract.

## Packaging options

| Option | Shape | For | Against |
| --- | --- | --- | --- |
| A. In the core `XmlEssentials` package | `CloudNimble.Text.Xml.Syndication` etc. in the runtime assembly | One package; trimming removes unused types from a Native AOT app | The runtime API is **released**: every type becomes permanent public surface in the Breakdance baseline, versioned with the reader. Podcast churn would force core releases. Package size grows for every user. |
| B. One `XmlEssentials.Formats` package | All models in one assembly | One thing to find and reference | Couples a frozen format (sitemap) to a churning one (podcast); one version number for unrelated changes |
| C. A package per domain | `XmlEssentials.Syndication` (RSS, Atom, podcast, OPML) and `XmlEssentials.Sitemaps` | Versions follow churn: Sitemaps rarely ships, Syndication ships with Podcasting 2.0. Each is small | Two packages to maintain |
| D. Models as source | A source generator, or a `contentFiles` package, that drops `partial` model types into the caller's compilation and their own context | The caller extends a model with their own elements as a `partial`; one context; no shared-context composition | Generated code in every caller; harder to service a fix; a second generator to test at 100/100 |
| E. XSD-driven only | Ship nothing; document generating from the published schema | No maintenance | Only works where a schema exists (not RSS, podcast, Atom, OPML); depends on a preview feature; schema-shaped names (`geo_location`, `changefreq` as string) |
| F. Building blocks only | The four pieces above, plus samples of each model | Smallest surface; fixes the parts callers get wrong | Every caller still writes ~700 lines for a podcast feed |
| G. Samples and docs only | Models live in `CloudNimble.XmlEssentials.Samples` | Zero support cost | Copy-paste; fixes never reach copies |

**Recommendation: C, with F first.** Ship the building blocks (in the Syndication package, or in core if the owner wants them there; see open questions), then `XmlEssentials.Sitemaps` (smallest, frozen, highest share of sites), then `XmlEssentials.Syndication` with RSS, Atom, OPML and the podcast extensions. Keep E as documentation for the schema-backed formats in rank 7. A is rejected because of the released-API cost and churn; D is worth revisiting if extension by `partial` turns out to matter more than extension data.

## API shape (*proposed*)

| Question | Proposal | Alternative considered |
| --- | --- | --- |
| Namespace | `CloudNimble.Text.Xml.Syndication`, `CloudNimble.Text.Xml.Sitemaps` | `CloudNimble.Text.Xml.Formats.*` (adds a level for nothing) |
| Names | Named for the format's elements: `RssFeed`, `RssChannel`, `RssItem`, `AtomFeed`, `AtomEntry`, `SitemapUrlSet`, `SitemapUrl`, `SitemapIndex`, `OpmlDocument`, `OpmlOutline` | `System.ServiceModel.Syndication`'s format-neutral `SyndicationFeed` + formatters. A neutral model loses what is particular to each format, and that package depends on `System.Xml`. |
| Podcast | `PodcastFeed`/`PodcastChannel`/`PodcastItem` deriving from the RSS types, adding iTunes and Podcasting 2.0 members | A generic `RssFeed<TChannel, TItem>`; extension objects hung off `RssItem`. Derivation reads best and the serializer maps inherited members already. Note [20](20-open-questions.md): an inherited member's namespace comes from the member, which is what these models want. |
| Unknown elements | Every model type has an `[XmlExtensionData]` member of type `XmlExtensionData`, so an unmodelled module round-trips instead of being dropped | Dropping them (the default `Skip` without a bag) silently loses data on rewrite |
| Typed values | `DateTimeOffset` via the converters above; `Uri` or `string` for links (open question); enums for `changefreq`, `itunes:type`, `itunes:episodeType`; `TimeSpan` for `itunes:duration`; a three-state `PodcastExplicit`-style value or `bool?` for explicit | Strings everywhere (what the samples do today) |
| Element names | Each member names its element and namespace exactly, with `Namespace = ""` for RSS's own elements, so `dc:title` is not read into `title` ([20](20-open-questions.md), decision 74 in [24](24-doc-findings-resolution.md)) | Relying on the default namespace match |
| Order | One canonical element order per type, the order of the format's own documentation | Preserving a source document's order. A built-in model cannot know a host's order, so a feed read and written again keeps its data, not its element order or byte form. That follows the library's stance that what is rewritten is rewritten by a named rule, the same way everywhere ([round-trip guarantees](02-xml-fidelity.md#round-trip-guarantees)): say so in the docs. |
| AOT | Each package ships a generated context (`SyndicationXmlContext`, `SitemapsXmlContext`) | Reflection only. Not acceptable: [12](12-aot-and-trimming.md) |
| Large sitemaps | A writer helper over `Utf8XmlWriter` that streams `url` elements and enforces 50,000 URLs and 50 MB per file and rolls into a `sitemapindex` | A `List<SitemapUrl>` that callers must split themselves |

### What a caller would write

Existing APIs only, plus types marked *proposed*. `XmlSerializer.Serialize(value, typeInfo)` / `Deserialize(input, typeInfo)` and `KnownNamespaces` exist today ([07](07-api-serializer.md)); everything named `Syndication*`, `Sitemap*`, `Podcast*` is proposed.

```csharp
using CloudNimble.Text.Xml;
using CloudNimble.Text.Xml.Serialization;
using CloudNimble.Text.Xml.Sitemaps;      // proposed package
using CloudNimble.Text.Xml.Syndication;   // proposed package

// Read a podcast feed: no model classes, no converters of your own.
byte[] bytes = await http.GetByteArrayAsync(feedUrl);
PodcastFeed? feed = XmlSerializer.Deserialize(bytes, SyndicationXmlContext.Default.PodcastFeed);   // proposed types
foreach (var item in feed!.Channel.Items)
{
    Console.WriteLine($"{item.PublishedOn:u} {item.Title} {item.Duration} explicit={item.Explicit}");
}

// Write a sitemap.
var urls = new SitemapUrlSet                                                                     // proposed
{
    Urls =
    [
        new SitemapUrl { Location = new Uri("https://example.com/"), LastModified = new DateOnly(2026, 12, 1), ChangeFrequency = SitemapChangeFrequency.Weekly },
    ],
};
string xml = XmlSerializer.Serialize(urls, SitemapsXmlContext.Default.SitemapUrlSet);           // proposed types
```

Reading a package type on its own uses the package's context, as above. A caller's own type that holds a package type (a `Show` with a `PodcastFeed` member) is listed on the caller's context, and a generated context generates metadata for every type it reaches through members ([10](10-source-generation.md)), so the caller's context would generate its own metadata for the package's types. Whether that works across assemblies (the package's converters, its internal members) or whether the caller should instead chain the package's context through `XmlSerializerOptions.TypeInfoResolverChain` ([07](07-api-serializer.md)) is an [open question](#open-questions).

## Strict and lenient reading

Two layers, treated differently.

| Layer | Stance | Why |
| --- | --- | --- |
| Well-formedness, encoding, DTDs | **Never relaxed.** A feed that is not well-formed XML is rejected with the reader's exact exception, as for every document ([02](02-xml-fidelity.md)). No recovery parser. | The library's contract and its W3C conformance. A model does not get to change the reader. |
| Encodings | Whatever the reader accepts. **Today that is UTF-8 only** ([02](02-xml-fidelity.md)): a feed declared `ISO-8859-1` or sent as UTF-16 is an `XmlException`. [26](26-expanded-encoding-support.md) designs UTF-16, UTF-32, US-ASCII and ISO-8859-1 and is not implemented. | Feeds in legacy encodings are common, so models for feeds raise the value of 26. Even with 26, `Fixtures/quick-xml/opennews_all.rss` (`koi8-r`) stays out of scope. The docs say so. |
| Values (dates, booleans, durations, enums) | **Tolerant on read, canonical on write**, with the accepted variants listed in the converter's documentation and each one tested. | This is where real feeds break their specs (dates with `GMT`, `yes` for explicit). Rejecting them makes the model useless; accepting them silently and writing them back unchanged makes output unpredictable. |
| Unknown elements and attributes | Kept in extension data. Because every model has an extension bag, `UnmappedMemberHandling.Disallow` does not reject them ([09](09-object-mapping.md): unknown members throw only when there is no bag); a caller who wants rejection checks that the bag is empty. | Feeds add modules constantly. |
| Required content (`channel/title`, `url/loc`) | Read as nullable/absent rather than `required`; a `Validate`-style check (*proposed*) reports what the format requires. | A reader of other people's feeds must not throw on a missing description. A writer can check before publishing. |
| Element order | Reading binds child elements by name whatever their order, and skips unknown ones (`XmlSerializerObjectMappingTests.Order_ReadsElementsInAnyOrder_AndSkipsUnknownOnes`). | Real feeds put `channel` children in every order; a fixed model reads them all. |

Every tolerated variant is something the converter accepts; it is never a setting that changes the reader.

## AOT and trimming

| Rule | How the proposal meets it |
| --- | --- |
| No reflection in a generated context ([12](12-aot-and-trimming.md)) | Each package's models are listed on its own generated context; converters are referenced by `[XmlConverter<T>]` (generic attribute), not `typeof`. |
| Never suppress a trim or AOT warning | Same rule applies to the packages; their tests publish with `PublishAot=true` and `IsReflectionEnabledByDefault=false`, as `CloudNimble.XmlEssentials.Tests.Aot` does. |
| No `System.Xml*` | The packages are runtime code: zero BCL XML, enforced by the same forbidden-reference test ([13](13-repo-and-packaging.md)). |
| Size | Models are plain classes; unused ones trim away. A package that is not referenced costs nothing, which is the main argument against option A. |

## Testing

Following [14](14-testing.md) and `AGENTS.md`:

| Kind | What |
| --- | --- |
| Real fixtures | Feeds and sitemaps as served, with their licence recorded in `Fixtures/README.md` (fixture licensing is already open in [20](20-open-questions.md)). At least: a hosted podcast feed (captivate is there), a WordPress RSS feed, a GitHub and a YouTube Atom feed, an OPML subscription list exported by a podcast app, a sitemap index with image and video entries. |
| Exact assertions | Whole values: each model property read from a fixture compared with `.Should().Be(...)`; the written document compared whole. No `Contain`. |
| Round trip | Read, write, read: the same infoset. Written from a model: byte-for-byte against a baseline (`[BreakdanceBaseline]`). |
| Converters | Every accepted date, boolean and duration variant, and every rejected one with its exact message. Dates go through `XmlLexicalTests` if they live in core. |
| Schema cross-check | For sitemaps, the XSD generator's output for `sitemap.xsd` compared with the hand-written model (names aside). Catches a missed element; keeps the generator honest. |
| Coverage | Each package gets its own gate at the core's 100/100, through real behaviour only. |
| Every OS | As the rest of the suite (rule 7 in [14](14-testing.md)). |

## Maintenance cost

| Package | Expected change rate | What triggers a release |
| --- | --- | --- |
| Sitemaps | Near zero | A search engine adds or deprecates an extension tag |
| Syndication: RSS, Atom, OPML | Near zero | A bug |
| Syndication: podcast | One to three times a year | Apple's spec update; a Podcasting 2.0 tag reaching "phase complete" |

The scope rule for podcast tags (Apple-documented plus phase-complete Podcasting 2.0, the rest in extension data) is what keeps the third row bounded. Without it this is the format that eats the budget.

## Open questions

| # | Question |
| --- | --- |
| 1 | Do the RFC 822 and W3C datetime converters belong in the core library (through `XmlLexical`, released forever) or in the Syndication/Sitemaps packages? |
| 2 | Should the core gain a placement for "this child element's text is CDATA" (the gap `PodcastCDataConverter` fills), or is a converter the right answer? |
| 3 | Should `KnownNamespaces` gain `const` URI fields so models and callers stop repeating them? |
| 4 | Should the encoding work in [26](26-expanded-encoding-support.md) come before feed models, since legacy-encoded feeds are common? |
| 5 | Can a caller's context list its own type that holds a package type, generating metadata for the package's types across the assembly boundary, or must it chain the package's context? If neither works cleanly, option D (models as source) moves up. |
| 6 | Links: `Uri` or `string`? Real feeds hold relative and malformed URLs that `Uri` rejects. |
| 7 | Two packages (Syndication, Sitemaps) or one? |
| 8 | Is there demand for writing podcast feeds (hosts) as much as reading them (apps)? It decides whether `[XmlPropertyOrder]` should follow Apple's examples exactly. |
| 9 | Should the rank-7 formats get guide pages under the XSD generator's preview label now, as a way to test the generator on real schemas? |
