using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FakturaAutomation.Application.Contracts;
using FakturaAutomation.Domain.Entities.Invoices;
using FakturaAutomation.Domain.ValueObjects;
using FakturaAutomation.Application.Common.Parsing;
using Microsoft.Extensions.Configuration;

// Jakob
/// <summary>
/// Udtrækker faktura-metadata ved at kalde OpenAI (vision) og få et struktureret JSON-svar
/// som valideres via et JSON Schema (response_format: json_schema).
///
/// Formålet er at gøre faktura-parsing deterministisk og maskinvaliderbar:
/// - Vi sender 1-3 PNG-sider som base64-data URLs
/// - Vi giver en meget specifik prompt (dansk faktura-parser)
/// - Vi kræver JSON der matcher et schema (strict = true)
/// - Vi mapper svaret til domæneobjektet InvoiceExtract
/// </summary>
public sealed class OpenAiInvoiceExtractionService : IInvoiceExtractionService
{
    // HttpClient injiceres (typisk via DI) så vi kan genbruge sockets korrekt.
    private readonly HttpClient _http;

    // API-key læses fra config (appsettings/user-secrets/env vars).
    private readonly string _apiKey;

    // Modelnavn læses fra config, med fallback til "gpt-4o-mini".
    private readonly string _model;

    public OpenAiInvoiceExtractionService(HttpClient http, IConfiguration cfg)
    {
        _http = http;

        // Fejl tidligt hvis API key mangler.
        _apiKey = cfg["OpenAI:ApiKey"] ?? throw new InvalidOperationException("Missing OpenAI:ApiKey");

        // Hvis model ikke er sat i config, bruges en default.
        _model = cfg["OpenAI:Model"] ?? "gpt-4o-mini";
    }

    /// <summary>
    /// "Debug" helper: Finder kun fakturanummeret fra første side.
    /// Bruges typisk til fejlsøgning eller tuning af prompt, uden at køre fuld extraction.
    ///
    /// Input: base64 PNG sider (som strings).
    /// Output: Kun selve fakturanummeret (eller "-" hvis ikke fundet).
    /// </summary>
    public async Task<string> DebugInvoiceNumberAsync(
        IReadOnlyList<string> pngBase64Pages,
        CancellationToken ct)
    {
        // Valider input tidligt.
        if (pngBase64Pages == null || pngBase64Pages.Count == 0)
            throw new ArgumentException("pngBase64Pages must contain at least one page", nameof(pngBase64Pages));

        // "parts" bliver content array'et til chat message:
        // - image_url parts (vision input)
        // - text part (instruktion/prompt)
        var parts = new List<object>();

        // Vi tager kun første side for at finde fakturanummeret,
        // da det næsten altid står på side 1 og sparer tokens/kroner.
        foreach (var b64 in pngBase64Pages.Take(1))
        {
            parts.Add(new
            {
                type = "image_url",
                image_url = new { url = $"data:image/png;base64,{b64}" }
            });
        }

        // Instruktion til modellen: returnér kun fakturanummeret som ren tekst.
        parts.Add(new
        {
            type = "text",
            text = @"
                    Du får et billede af en dansk faktura.
                    Find den linje hvor der står noget ala 'Fakturanr.', 'Fakturanummer' eller 'Faktura nr.'.

                    Svar KUN med selve fakturanummeret, præcis som det står, uden label.
                    Hvis der for eksempel står 'Fakturanr.: DSIB-2025-004567',
                    skal du svare: DSIB-2025-004567

                    Hvis du ikke kan finde et fakturanummer, så svar med en enkelt bindestreg: -
                    "
        });

        // Request payload til /v1/chat/completions.
        // Her bruger vi "messages" med role=user og content=parts (multimodal).
        var payload = new
        {
            model = _model,
            messages = new[] { new { role = "user", content = parts } },

            // Meget lille output forventes: kun et fakturanummer.
            max_tokens = 100,

            // temperature=0 gør output mere deterministisk.
            temperature = 0
        };

        // Bygger HTTP request manuelt, så vi kan styre headers og JSON.
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        // Send request.
        using var res = await _http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);

        // Hvis OpenAI returnerer fejl (401, 429, 500...), kastes exception med rå body for debug.
        if (!res.IsSuccessStatusCode)
            throw new InvalidOperationException($"OpenAI debug error {(int)res.StatusCode}: {body}");

        // Parse JSON svar og hent "choices[0].message.content".
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        if (!root.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
            throw new InvalidOperationException($"OpenAI debug error: missing choices. Raw body: {body}");

        var text = choices[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        // Returnér tom streng hvis content er null.
        return text ?? "";
    }

    /// <summary>
    /// Udfører fuld extraction af fakturafelter (invoiceNumber, stayPeriodStart/end, bookingNumber, priser, etc.)
    /// ved hjælp af JSON schema response_format, så vi får struktureret og maskinvaliderbar output.
    /// </summary>
    public async Task<InvoiceExtract> ExtractAsync(IReadOnlyList<string> pngBase64Pages, CancellationToken ct)
    {
        // Valider input.
        if (pngBase64Pages == null || pngBase64Pages.Count == 0)
            throw new ArgumentException("pngBase64Pages must contain at least one page", nameof(pngBase64Pages));

        var parts = new List<object>();

        // Vi sender kun op til 3 sider for at holde token- og omkostningsforbrug nede.
        // Hvis fakturaer ofte er længere, kan dette hæves - men det koster typisk mere.
        foreach (var b64 in pngBase64Pages.Take(3))
        {
            parts.Add(new
            {
                type = "image_url",
                image_url = new { url = $"data:image/png;base64,{b64}" }
            });
        }

        // Prompten beskriver præcis hvilke felter vi vil have, og hvordan de skal findes.
        parts.Add(new { type = "text", text = ExtractionPrompt });

        // Payload til OpenAI.
        // response_format=json_schema betyder: modellen skal returnere JSON der passer til schemaet.
        // strict=true betyder: ingen ekstra felter, ingen forklaring, skal validere.
        var payload = new
        {
            model = _model,
            messages = new[] { new { role = "user", content = parts } },

            response_format = new
            {
                type = "json_schema",
                json_schema = new
                {
                    name = "invoice_fields",
                    strict = true,
                    schema = new
                    {
                        type = "object",
                        properties = new
                        {
                            // Tekstfelter: tillad tom streng (minLength=0),
                            // så vi kan "ikke fundet" uden at bryde schemaet.
                            invoiceNumber = new { type = "string", minLength = 0 },

                            // Datoer forventes som dd.MM.yyyy eller dd-MM-yyyy.
                            // pattern kræver 2 cifre dag, separator, 2 cifre måned, separator, 4 cifre år.
                            stayPeriodStart = new { type = "string", pattern = "^[0-9]{2}[.-][0-9]{2}[.-][0-9]{4}$" },
                            stayPeriodEnd = new { type = "string", pattern = "^[0-9]{2}[.-][0-9]{2}[.-][0-9]{4}$" },

                            bookingNumber = new { type = "string", minLength = 0 },

                            // Tal:
                            // - priceExVatDKK: beløb eks moms
                            // - price: beløb inkl moms
                            priceExVatDKK = new { type = "number" },
                            price = new { type = "number" },

                            // Antal personer: integer (heltal), minimum 0.
                            numberOfPeople = new { type = "integer", minimum = 0 },

                            // Liste af navne. default = [] hvis der ikke findes nogen.
                            guestNames = new
                            {
                                type = "array",
                                items = new { type = "string", minLength = 1 },
                                @default = Array.Empty<string>()
                            },

                            // Lille forklaring på hvilken tekst der blev brugt til at finde pris eks moms.
                            source_hint = new { type = "string", minLength = 0 }
                        },

                        // Alle felter kræves af schemaet for at gøre mapping enkel og robust.
                        // Hvis noget ikke kan findes, forventer prompten at modellen returnerer
                        // "" eller 0 eller [] afhængigt af typen.
                        required = new[]
                        {
                            "invoiceNumber",
                            "stayPeriodStart",
                            "stayPeriodEnd",
                            "bookingNumber",
                            "priceExVatDKK",
                            "price",
                            "numberOfPeople",
                            "guestNames",
                            "source_hint"
                        },

                        // Ingen ekstra properties tilladt (strict struktur).
                        additionalProperties = false
                    }
                }
            },

            // Deterministisk output.
            temperature = 0,

            // Plads nok til JSON + evt. længere navnelister.
            max_tokens = 800
        };

        // Send HTTP request.
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using var res = await _http.SendAsync(req, ct);

        // Ved fejl, læs body og smid exception med detaljer.
        if (!res.IsSuccessStatusCode)
        {
            var body = await res.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"OpenAI error {(int)res.StatusCode}: {body}");
        }

        // Læs JSON respons som JsonDocument (OpenAI's wrapper format).
        var doc = await res.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: ct);
        if (doc is null)
            throw new InvalidOperationException("OpenAI returned an empty or invalid JSON response.");

        var root = doc.RootElement;

        // OpenAI svar indeholder "choices" array. Vi forventer mindst 1 choice.
        if (!root.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0)
            throw new InvalidOperationException(
                $"OpenAI error: missing choices in response. Raw body: {await res.Content.ReadAsStringAsync(ct)}");

        // I structured output mode ligger JSON typisk i message.content som en string.
        var json = choices[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        if (string.IsNullOrWhiteSpace(json))
            throw new InvalidOperationException("OpenAI error: content is empty in structured response.");

        // Deserialize modellen's JSON til en DTO (case-insensitive for robusthed).
        var dto = JsonSerializer.Deserialize<ExtractDto>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        })!;

        // Parse datoer i dansk format.
        // Hvis parsing fejler, bruger vi DateTime.MinValue som "invalid marker".
        // (Alternativt kunne man kaste exception eller bruge nullable DateTime).
        DateTime checkIn = DanishDate.TryParse(dto.stayPeriodStart ?? "", out var dci)
            ? dci
            : DateTime.MinValue;

        DateTime checkOut = DanishDate.TryParse(dto.stayPeriodEnd ?? "", out var dco)
            ? dco
            : DateTime.MinValue;

        // Map fra DTO til domæneobjekt (InvoiceExtract).
        // - Hvis string-felter er null => brug ""
        // - Hvis tal er null => brug 0m
        return new InvoiceExtract
        {
            BookingId = dto.bookingNumber ?? "",
            InvoiceNumber = dto.invoiceNumber ?? "",
            Total = dto.priceExVatDKK ?? 0m,
            TotalPrice = dto.price ?? 0m,
            PriceExVAT = dto.priceExVatDKK ?? 0m,
            AmountOfPeople = dto.numberOfPeople,
            GuestNames = dto.guestNames,
            SourceHint = dto.source_hint ?? "",
            CheckIn = checkIn,
            CheckOut = checkOut
        };
    }

    /// <summary>
    /// Prompten beskriver præcist hvordan modellen skal udtrække felterne.
    /// Den er meget "restriktiv" for at undgå hallucinationer:
    /// - "opfind ikke"
    /// - "returnér tom streng" / "0" ved tvivl
    /// - prioriteringsregler for opholdsdatoer og bookingnummer
    ///
    /// Bemærk: Prompt + schema er jeres vigtigste "kontrakt" for stabil extraction.
    /// </summary>
    private const string ExtractionPrompt = @"
Du er en dansk faktura-parser. Ud fra billederne skal du udtrække disse felter:

- invoiceNumber: fakturanummeret.
  * Find teksten ved 'Fakturanummer', 'Fakturanr.' eller 'Faktura nr.'.
  * Læs præcis den værdi, der står ved siden af eller efter labelen, f.eks.:
      'Fakturanr.: DSIB-2025-004567' -> invoiceNumber = 'DSIB-2025-004567'
  * Vælg ALDRIG bookingnummer, kundenummer, CVR eller andre numre som fakturanummer.
  * Du må ALDRIG opfinde eller gætte et fakturanummer. Hvis du ikke kan finde det tydeligt, returnér en tom streng "".

- stayPeriodStart: startdato for opholdet.
  * Brug i første omgang den tekstlinje der starter med 'Ophold:' og læs den første dato dér.
  * Hvis der IKKE findes en linje med 'Ophold:', brug den tidligste dato i linjetabellen under 'Dato'.
  * Eksempler på gyldige formater: 27.10.2025, 27-10-2025.

- stayPeriodEnd: slutdato for opholdet.
  * Brug i første omgang den tekstlinje der starter med 'Ophold:' og læs den sidste dato dér.
  * Hvis der IKKE findes en linje med 'Ophold:', brug den seneste dato i linjetabellen under 'Dato'.

- bookingNumber: bookingnummeret.
  * TRIN 1: Søg efter en linje med en label der indeholder ordet 'Booking'
    - Eksempler: 'Booking ID', 'BookingID', 'Booking nr.', 'Bookingnummer', 'Booking number'.
    - Tag den værdi (tekst/nummer) der står efter labelen på samme linje.
    - I eksemplet 'Booking ID: 350740885' skal bookingNumber være '350740885'.
  * TRIN 2: Hvis der ikke findes en tydelig label med 'Booking':
    - Søg efter linjer med ord som 'Reservation', 'Rejsenr.', 'Rejse nr.', 'Reference', 'Ref.' der står tæt på oplysninger om kunden/opholdet.
    - Brug igen værdien efter labelen på samme linje.
  * VIGTIGT: 
    - Vælg ALDRIG et nummer der tydeligt er noget andet:
        - CVR-nummer (CVR, Tax ID, VAT).
        - Konto- eller registreringsnummer (Konto, Reg.nr., IBAN, SWIFT, Bank).
        - Fakturanummer (Fakturanr., Invoice no.).
        - Telefonnummer (tlf, phone, +45 osv.).
    - Hvis der er flere mulige bookingnumre, så vælg det der står tættest på ord som 'Kunde', 'Guest', 'Customer', 'Ophold', 'Rejse'.
    - Du må ikke opfinde eller gætte bookingnummer. Hvis du ikke kan finde et, skal bookingNumber være en tom streng "".

- priceExVatDKK: prisen uden moms i DKK.
  * Brug i første omgang feltet 'Nettobeløb' (eller 'Net amount', 'Pris uden moms.', 'momsfrit', 'Total excl. VAT').
  * Hvis 'Nettobeløb' ikke findes, men der findes både 'Moms' og 'Total inkl. moms':
      - aflæs total inkl. moms (DKK),
      - beregn pris eks. moms som: net = round(total / 1.25, 2).
  * Hvis ingen af disse findes, så brug det beløb der er tydeligt markeret som ekskl. moms.
  * Brug punktum som decimalseparator i JSON (f.eks. 9000.00, ikke 9.000,00).

- price: prisen INKL. moms i DKK (totalbeløbet kunden skal betale).
  * Brug i første omgang feltet 'Total inkl. moms', 'Beløb at betale', 'Total amount', 'Total incl. VAT'.
  * Hvis der kun står pris ekskl. moms og momsbeløb (f.eks. 'Nettobeløb' og 'Moms 25 %'):
      - beregn total inkl. moms som: total = round(net * 1.25, 2), hvis momssatsen er 25 %.
  * Brug punktum som decimalseparator i JSON (f.eks. 11250.00).

- numberOfPeople: antal personer (gæster/håndværkere) som opholdet dækker.

   * PRIMÆR METODE: Tæl hvor mange PERSONNAVNE der fremgår af fakturaen.
     - Personerne er håndværkere, så antag ALLE registrerede personer er voksne (ingen børn).
     - Der kan være navne på mange sprog (internationalt personale). Du skal derfor genkende generelle personnavne, f.eks.:
         - 'John Smith'
         - 'Piotr Kowalski'
         - 'Ahmed Hassan'
         - 'Carlos Fernández'
         - 'Li Wei'
         - 'Marek Nowak'
         - 'Ivan Petrov'
     - Personnavne kan være:
         - Fornavn + efternavn
         - Fornavn + mellemnavn + efternavn
         - Initial + efternavn (f.eks. 'J. Novak')
         - Ikke-danske specialtegn (Ł, Č, Ć, Ö, Ü, ß, etc.) er helt normale.

     - Kilde til navne kan være felter som:
         - 'Gæster', 'Guests', 'Workers', 'Participants', 'Håndværkere', 'Crew'
         - Lister med navne under bookingoplysninger
         - Navne listet én per linje i en tabel

   * DU MÅ **IKKE** tælle følgende som personer:
         - Firmanavne ('A/S', 'ApS', 'Ltd', 'GmbH', 'Company', 'Contractors', 'Builders', etc.)
         - Afdelingsnavne ('Maintenance Team', 'Electrical Dept.', 'Service Group')
         - Adresser, CVR-numre, telefonnumre, e-mails, IBAN/SWIFT
         - Roller eller titler uden navn (f.eks. 'Manager', 'Supervisor', 'Team Lead')
         - Navne der er en del af firmaets stamdata (f.eks. 'Carlsberg A/S', 'Novo Nordisk')

   * SEKUNDÆR METODE (fallback):
         - Hvis der ingen navneliste findes:
             - Kig efter felter som: 'Antal personer', 'Number of guests', 'Guests', 'Adults'.
             - Brug den værdi der står dér.

   * Hvis der hverken findes navne eller felter der angiver antal gæster:
         - Sæt numberOfPeople = 0.

   * numberOfPeople skal være et heltal (integer) i JSON.

 - guestNames: liste over personnavnene der er identificeret på fakturaen.
   * Udfyld med ALLE personnavne, ét navn per element, uden ekstra noter.
   * Brug samme kilde som ovenfor (navnelister, tabeller, felter som 'Guests'/'Workers').
   * Hvis du ikke finder nogen navne, så returnér en tom liste [] – men udfyld stadig numberOfPeople baseret på evt. antal-feltet.

 - source_hint: skriv kort hvilken tekst du brugte til at finde pris eks. moms
  (f.eks. 'Nettobeløb', 'Total inkl. moms / moms 25 %').

Formater datoer som streng i enten 'dd.MM.yyyy' eller 'dd-MM-yyyy'.

Hvis en værdi ikke kan findes med høj sikkerhed:
- brug "" (tom streng) for tekstfelter
- brug 0 for talfelter (f.eks. priceExVatDKK, price, numberOfPeople), når det er nødvendigt for at overholde schemaet.

Returnér KUN gyldig JSON som passer til schemaet – ingen forklaring, ingen ekstra felter.
";

    /// <summary>
    /// DTO som matcher schema'et vi beder OpenAI om at returnere.
    /// Hold denne i sync med JSON schema'et:
    /// - property names skal matche (invoiceNumber, stayPeriodStart, ...)
    /// - typer skal passe (decimal?, int, List<string>, ...)
    ///
    /// Bemærk: numberOfPeople er non-nullable int fordi schema kræver det.
    /// </summary>
    private sealed class ExtractDto
    {
        public string? invoiceNumber { get; set; }
        public string? stayPeriodStart { get; set; }
        public string? stayPeriodEnd { get; set; }
        public string? bookingNumber { get; set; }
        public decimal? priceExVatDKK { get; set; }
        public decimal? price { get; set; }

        // Schema kræver dette felt; derfor kan vi bruge int (0 som default).
        public int numberOfPeople { get; set; }

        // Schema kræver guestNames; default til tom liste.
        public List<string> guestNames { get; set; } = new();

        public string? source_hint { get; set; }
    }
}
