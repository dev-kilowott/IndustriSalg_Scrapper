using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using WebScraperForIndustriSalg.Models;

namespace WebScraperForIndustriSalg.Controllers
{
    public class WebScraperController : Controller
    {
        public IActionResult Index()
        {
            var model = new ScraperModel();
            return View(model);
        }
        [HttpPost]
        public virtual async Task<IActionResult> StartScraping(ScraperModel model)
        {
            if (ModelState.IsValid)
            {
                var dinNumber = model.DINNumber;
                Stopwatch stop = new Stopwatch();
                stop.Start();
                var kouboutResults = await ScrapeKoubal(model);
                stop.Stop();
                var kouboutTime = stop.ElapsedMilliseconds / 1000;
                //stop.Reset();
                //stop.Start();
                //var schaeferResults = await ScrapeScahefer(dinNumber);
                //stop.Stop();
                //var schaeferTime = stop.ElapsedMilliseconds / 1000;
                var koubout = kouboutResults.FirstOrDefault() ?? new Dictionary<string, string>();
                //var schaefer = schaeferResults.FirstOrDefault() ?? new Dictionary<string, string>();

                // Combine all keys
                //var allKeys = koubout.Keys.Union(schaefer.Keys).Distinct();
                var results = new ScraperResults
                {
                    Kobout = kouboutResults,
                    Schaefer = new(),
                    KoboutTimeTaken = kouboutTime,
                    SchaeferTimeTaken = 0
                };
                // Build a comparison list
                //var allKeys = kouboutResults.FirstOrDefault().Keys.Union(schaeferResults.FirstOrDefault().Keys);
                //foreach (var dict1 in kouboutResults)
                //{
                //    foreach (var dict2 in schaeferResults)
                //    {
                //        foreach (var kvp1 in dict1)
                //        {
                //            foreach (var kvp2 in dict2)
                //            {
                //                if (string.Equals(kvp1.Value?.Trim(), kvp2.Value?.Trim(), StringComparison.OrdinalIgnoreCase))
                //                {
                //                    if (!results.Comparison.Any(r => r.Property == $"{kvp1.Key} ↔ {kvp2.Key}"))
                //                    {
                //                        results.Comparison.Add(new ComparisonModel
                //                        {
                //                            Property = $"{kvp1.Key} ↔ {kvp2.Key}",
                //                            KoboutValue = kvp1.Value,
                //                            SchaeferValue = kvp2.Value,
                //                            Match = true
                //                        });
                //                    }
                //                }
                //            }
                //        }
                //    }
                //}


                //results.Comparison= allKeys.Select(key => new ComparisonModel
                //{
                //    Property = key,
                //    KoboutValue = koubout.ContainsKey(key) ? koubout[key] : "—",
                //    SchaeferValue = schaefer.ContainsKey(key) ? schaefer[key] : "—",
                //    Match = (koubout.ContainsKey(key) && schaefer.ContainsKey(key) &&
                //             koubout[key].Trim().Equals(schaefer[key].Trim(), StringComparison.OrdinalIgnoreCase))
                //}).ToList();
                //await ExportScrapedResultsToExcel(kouboutResults, schaeferResults);
                var oldList = kouboutResults.ToList();
                if (koubout.Any())
                {
                    kouboutResults.Remove(kouboutResults.Last());
                    results.Kobout = oldList;
                }
                await ExportScrapedResultsToExcel(kouboutResults, new List<Dictionary<string, string>>(),model);
                
                return View(results);
                

            }
            else
            {
                var errors = String.Join(",",ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage + " | " + e.Exception?.Message)
                .ToList());
                return View("Index", model);
            }

        }
        public async Task<List<Dictionary<string,string>>> ScrapeUrls(List<string> urls, IWebDriver baseDriver)
        {
            
            //List<Dictionary<string, string>> allProducts = new();

            //foreach (var url in urls)
            //{
            //    ((IJavaScriptExecutor)driver).ExecuteScript("window.open();");
            //    driver.SwitchTo().Window(driver.WindowHandles.Last());
            //    driver.Navigate().GoToUrl(url);

            //    // wait for the product information section
            //    WebDriverWait wait = new(driver, TimeSpan.FromSeconds(40));
            //    wait.Until(d => d.FindElements(By.CssSelector(".product-specifications.main-specs .spec-item")).Count > 3);

            //    var productDiv = driver.FindElement(By.CssSelector(".product-information"));
            //    var title = productDiv.FindElement(By.TagName("h1")).Text.Trim();

            //    var specItems = productDiv.FindElements(By.CssSelector(".spec-item"));
            //    Dictionary<string, string> specs = new();

            //    foreach (var item in specItems)
            //    {
            //        try
            //        {
            //            var key = item.FindElement(By.CssSelector(".spec-desc")).Text.Trim();
            //            var value = item.FindElement(By.CssSelector(".spec-value")).Text.Trim();
            //            specs[key] = value;
            //        }
            //        catch { /* skip incomplete ones */ }
            //    }

            //    specs["Title"] = title;
            //    specs["Url"] = url;

            //    allProducts.Add(specs);

            //    // Close tab
            //    driver.Close();
            //    driver.SwitchTo().Window(driver.WindowHandles.First());

            //}
            var allProducts = new ConcurrentBag<Dictionary<string, string>>();

            // Limit parallelism (you can increase, but Chrome eats RAM)
            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = 3 // Try 3–5 based on your CPU/RAM
            };

            await Parallel.ForEachAsync(urls, parallelOptions, async (url, token) =>
            {
                IWebDriver driver = null;

                try
                {
                    // NEW INSTANCE
                    driver = CreateNewDriverLike(baseDriver);
                    driver.Navigate().GoToUrl(url);

                    // wait for product info section
                    WebDriverWait wait = new(driver, TimeSpan.FromSeconds(40));
                    wait.Until(d => d.FindElements(
                        By.CssSelector(".product-specifications.main-specs .spec-item")
                    ).Count > 3);

                    var productDiv = driver.FindElement(By.CssSelector(".product-information"));
                    var title = productDiv.FindElement(By.TagName("h1")).Text.Trim();

                    var specItems = productDiv.FindElements(By.CssSelector(".spec-item"));
                    Dictionary<string, string> specs = new();

                    foreach (var item in specItems)
                    {
                        try
                        {
                            var key = item.FindElement(By.CssSelector(".spec-desc")).Text.Trim();
                            var value = item.FindElement(By.CssSelector(".spec-value")).Text.Trim();
                            specs[key] = value;
                        }
                        catch { /* skip incomplete ones */ }
                    }

                    specs["Title"] = title;
                    specs["Url"] = url;

                    allProducts.Add(specs);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"FAILED: {url}\n{ex.Message}");
                }
                finally
                {
                    driver?.Quit(); // CLOSE ENTIRE BROWSER INSTANCE
                }
            });
            return allProducts.ToList();
        }

        public virtual async Task<List<Dictionary<string, string>>> ScrapeKoubal(ScraperModel model)
        {
            var options = new ChromeOptions();
            using (var driver = new ChromeDriver(ChromeDriverService.CreateDefaultService(),options,TimeSpan.FromMinutes(3)))
            {
                var kurl = GenerateKouboutUrl(model);
                driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(10);
                driver.Manage().Timeouts().PageLoad = TimeSpan.FromMinutes(10);
                driver.Navigate().GoToUrl(kurl);
                var wrappers = driver.FindElements(By.CssSelector("div.list-items-wrapper.utlz-row"));
                try
                {
                    var noProductsDiv = driver.FindElement(By.CssSelector("div.no-products-found h2"));
                    if (noProductsDiv != null &&
                        noProductsDiv.Text.Trim().Contains("Er zijn geen producten gevonden", StringComparison.OrdinalIgnoreCase))
                    {
                        // Return empty result set
                        return new List<Dictionary<string, string>>();
                    }
                }
                catch (NoSuchElementException)
                {
                    // Element not present -> continue normally
                }
                // Pick the one that has child elements (non-empty)
                var nonEmptyWrapper = wrappers.FirstOrDefault(w => w.FindElements(By.CssSelector(".cmp-product-list-item")).Count > 0);
                var urls = new List<string>();
                int totalProducts = 0;
                if (nonEmptyWrapper != null)
                {
                    // Get all child items inside that wrapper
                    var element = driver.FindElement(By.CssSelector("p.product-counter"));
                    string text = element.Text;   // "Product 1 - 32 van 412"

                    // Extract last number using regex
                    var match = Regex.Match(text, @"(\d+)$");
                    totalProducts = int.Parse(match.Value);
                    var productItems = nonEmptyWrapper.FindElements(By.CssSelector(".cmp-product-list-item")).ToList();
                    var baseUrl = "https://kobout.nl";
                    if (productItems.Count > 30)
                    {
                        productItems = productItems.Take(30).ToList();
                    }
                    foreach (var item in productItems)
                    {
                        try
                        {
                            // Find the <a> tag inside each item
                            var link = item.FindElement(By.CssSelector("a.clickthrough"));
                            var href = link.GetAttribute("href");

                            // If href is relative, build full URL
                            if (!href.StartsWith("http"))
                            {
                                href = $"{baseUrl}{href}";
                            }

                            urls.Add(href);
                        }
                        catch (NoSuchElementException)
                        {
                            // Some items may not have <a> — skip them
                            continue;
                        }
                    }
                }
                var results = await ScrapeUrls(urls, driver);
                results.Add(new Dictionary<string, string> { { "Total Items",totalProducts.ToString() }  });
                return results;

            }
        }
        public virtual async Task<List<Dictionary<string, string>>> ScrapeScahefer(string din)
        {
            var options = new ChromeOptions();
            using (var driver = new ChromeDriver())
            {
                driver.Navigate().GoToUrl($"https://shop.schaefer-peters.com/sp/en/search/?SP_B2B_LIVE_ENU_R%5BrefinementList%5D%5BNORMNO%5D%5B0%5D={din}");
                driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(10);
                WebDriverWait wait = new(driver, TimeSpan.FromSeconds(10));
                wait.Until(d => d.FindElement(By.CssSelector("#algoliaHitsList")));
                var baseUrl = "https://shop.schaefer-peters.com";
                var hitsList = driver.FindElement(By.CssSelector("#algoliaHitsList"));
                var urls = new List<string>();
                var productLinks = hitsList.FindElements(By.CssSelector("a.itemlistElement__description.gtm-product-click")).ToList();

                // Limit to 10 items if too many
                if (productLinks.Count > 10)
                {
                    productLinks = productLinks.Take(10).ToList();
                }

                foreach (var item in productLinks)
                {
                    try
                    {
                        var href = item.GetAttribute("href");
                        if (!href.StartsWith("http"))
                        {
                            href = $"{baseUrl}{href}";
                        }

                        urls.Add(href);
                    }
                    catch (NoSuchElementException)
                    {
                        continue;
                    }
                }
                
                var results = await ScrapeSchaeferUrls(urls, driver);

                return results;

            }
        }
        public async Task<List<Dictionary<string, string>>> ScrapeSchaeferUrls(List<string> urls, IWebDriver driver)
        {
            //string baseUrl = "https://www.yourdomain.com"; // change to actual domain
            var results = new List<Dictionary<string, string>>();
            var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));

            foreach (var url in urls)
            {
                try
                {
                    // Open product page in a new tab
                    ((IJavaScriptExecutor)driver).ExecuteScript($"window.open('{url}', '_blank');");
                    var tabs = driver.WindowHandles;
                    driver.SwitchTo().Window(tabs.Last());

                    // Wait for both key sections to appear
                    wait.Until(d => d.FindElement(By.CssSelector(".itemcardMain")));
                    wait.Until(d => d.FindElement(By.CssSelector(".itemcardAttributes")));

                    var data = new Dictionary<string, string>();

                    // === Product Main Info ===
                    var mainDiv = driver.FindElement(By.CssSelector(".itemcardMain"));
                    data["Title"] = mainDiv.FindElement(By.CssSelector(".itemcardHeadline")).Text.Trim();
                    data["Summary"] = mainDiv.FindElement(By.CssSelector(".itemcardSummary")).Text.Trim();

                    // === Amount Lines (Item Details) ===
                    var amountLines = mainDiv.FindElements(By.CssSelector(".amountLine"));
                    foreach (var line in amountLines)
                    {
                        try
                        {
                            var label = line.FindElement(By.CssSelector(".amountLine__label")).Text.Trim();
                            var value = line.FindElement(By.CssSelector(".amountLine__value")).Text.Trim();
                            data[label] = value;
                        }
                        catch { /* ignore malformed rows */ }
                    }

                    // === Technical Data Table ===
                    var techDiv = driver.FindElement(By.CssSelector(".itemcardAttributes"));
                    var rows = techDiv.FindElements(By.CssSelector("table.itemcardAttributesTable tr"));
                    foreach (var row in rows)
                    {
                        var cells = row.FindElements(By.TagName("td"));
                        if (cells.Count == 2)
                        {
                            var key = cells[0].Text.Trim();
                            var value = cells[1].Text.Trim();
                            data[key] = value;
                        }
                    }
                    data.Add("Url", url);
                    results.Add(data);

                    // Close current tab and switch back
                    driver.Close();
                    driver.SwitchTo().Window(tabs.First());
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error scraping {url}: {ex.Message}");
                    // Close tab if still open
                    if (driver.WindowHandles.Count > 1)
                    {
                        driver.Close();
                        driver.SwitchTo().Window(driver.WindowHandles.First());
                    }
                }
            }

            return results;
        }
        private async Task ExportScrapedResultsToExcel(List<Dictionary<string, string>> koboutResults, List<Dictionary<string, string>> schaeferResults, ScraperModel scraperModel)
        {
            var fileName = $"ScrapedResults_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
            var exportFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "exports");
            if (!Directory.Exists(exportFolder))
            {
                Directory.CreateDirectory(exportFolder);
            }
            var filePath = Path.Combine(exportFolder, fileName);

            using (var workbook = new XLWorkbook())
            {
                // 🧩 Sheet 1 - Kobout Data
                // 🧩 Sheet 1 - Kobout Data
                var wsKobout = workbook.Worksheets.Add("Kobout");

                // --------------------------------------------------
                // 🔍 WRITE FILTER PARAMETERS (ScraperModel)
                // --------------------------------------------------
                int fRow = 1;
                wsKobout.Cell(fRow, 1).Value = "Filter";
                wsKobout.Cell(fRow, 2).Value = "Value";
                fRow++;

                wsKobout.Cell(fRow++, 1).Value = "DINNumber";
                wsKobout.Cell(fRow - 1, 2).Value = scraperModel.DINNumber;

                wsKobout.Cell(fRow++, 1).Value = "Diameter";
                wsKobout.Cell(fRow - 1, 2).Value = scraperModel.Diameter;

                wsKobout.Cell(fRow++, 1).Value = "Surface";
                wsKobout.Cell(fRow - 1, 2).Value = scraperModel.Surface ?? "";

                wsKobout.Cell(fRow++, 1).Value = "Quality";
                wsKobout.Cell(fRow - 1, 2).Value = scraperModel.Quality ?? "";

                wsKobout.Cell(fRow++, 1).Value = "LengthMM";
                wsKobout.Cell(fRow - 1, 2).Value = scraperModel.LengthMM ?? "";

                // Add 1 empty row for spacing
                fRow++;

                // --------------------------------------------------
                // 🧪 WRITE SCRAPED DATA BELOW FILTERS
                // --------------------------------------------------
                if (koboutResults != null && koboutResults.Any())
                {
                    // Collect all unique keys (headers)
                    var allKeys = koboutResults.SelectMany(d => d.Keys).Distinct().ToList();

                    // Write headers (start below filters)
                    int headerRow = fRow;
                    for (int col = 0; col < allKeys.Count; col++)
                        wsKobout.Cell(headerRow, col + 1).Value = allKeys[col];

                    // Write data (start from next row)
                    int dataRowStart = headerRow + 1;

                    for (int row = 0; row < koboutResults.Count; row++)
                    {
                        var dict = koboutResults[row];
                        for (int col = 0; col < allKeys.Count; col++)
                        {
                            dict.TryGetValue(allKeys[col], out var val);
                            wsKobout.Cell(dataRowStart + row, col + 1).Value = val ?? string.Empty;
                        }
                    }

                    wsKobout.Columns().AdjustToContents();
                }
                else
                {
                    wsKobout.Cell(fRow, 1).Value = "No data found.";
                }


                // 🔩 Sheet 2 - Schaefer Data
                var wsSchaefer = workbook.Worksheets.Add("Schaefer");

                if (schaeferResults != null && schaeferResults.Any())
                {
                    var allKeys = schaeferResults.SelectMany(d => d.Keys).Distinct().ToList();

                    for (int col = 0; col < allKeys.Count; col++)
                        wsSchaefer.Cell(1, col + 1).Value = allKeys[col];

                    for (int row = 0; row < schaeferResults.Count; row++)
                    {
                        var dict = schaeferResults[row];
                        for (int col = 0; col < allKeys.Count; col++)
                        {
                            dict.TryGetValue(allKeys[col], out var val);
                            wsSchaefer.Cell(row + 2, col + 1).Value = val ?? string.Empty;
                        }
                    }

                    wsSchaefer.Columns().AdjustToContents();
                }
                else
                {
                    wsSchaefer.Cell(1, 1).Value = "No data found.";
                }

                workbook.SaveAs(filePath);
            }

            
        }
        private string GenerateKouboutUrl(ScraperModel model)
        {
            string baseUrl = "https://kobout.nl/EN/productsearch/search.aspx?searchtext=&from=0&pageSize=32";

            var filters = new List<string>();

            if (!string.IsNullOrWhiteSpace(model.DINNumber))
                filters.Add($"NORM[{model.DINNumber}]");

            if (model.Diameter > 0)
                filters.Add($"DIAM[{model.Diameter.ToString("0.##", new CultureInfo("nl-NL"))}]");

            if (!string.IsNullOrWhiteSpace(model.LengthMM))
                filters.Add($"LENGTE[{model.LengthMM}]");

            if (!string.IsNullOrWhiteSpace(model.Quality))
                filters.Add($"KW[{model.Quality}]");

            if (!string.IsNullOrWhiteSpace(model.Surface))
                filters.Add($"OPPERV[{model.Surface.ToLower()}]");

            // If no filters → return only base URL
            if (!filters.Any())
                return baseUrl;

            // Join filters with |
            string filterString = string.Join("|", filters);

            // Encode and append as filters%5B%5D=
            //string encoded = Uri.EscapeDataString(filterString);
            string encoded =
    filterString
        .Replace("[", "%5B")
        .Replace("]", "%5D")
        .Replace("|", "%7C")
        .Replace(" ", "%20");   // optional, safe for URLs


            return $"{baseUrl}&filters%5B%5D={encoded}";
        }
        private IWebDriver CreateNewDriverLike(IWebDriver originalDriver)
        {
            var chromeDriver = originalDriver as OpenQA.Selenium.Chrome.ChromeDriver;
            var originalOptions = chromeDriver?.Capabilities;

            var options = new ChromeOptions();

            // Copy arguments from original driver
            foreach (var arg in originalOptions.GetCapability("chrome")?
                                                  .ToString()
                                                  .Split("--")
                                                  .Where(a => !string.IsNullOrWhiteSpace(a)) ?? [])
            {
                options.AddArgument("--" + arg.Trim());
            }

            // Add any defaults (just to be safe)
            options.AddExcludedArgument("enable-automation");
            options.AddAdditionalOption("useAutomationExtension", false);

            return new OpenQA.Selenium.Chrome.ChromeDriver(options);
        }

        public virtual async Task<IActionResult> Industrisalg()
        {
            var model = new IndustriSalgModel();
            return View(model);
        }
        [HttpPost]
        public virtual async Task<IActionResult> Industrisalg(IndustriSalgModel model)
        {
            var scraperModel = new ScraperModel();
            var parts= Parse(model.ArticleNumber);
            if(parts.Notes.Contains("Imperial"))
            {
                //Convert to Metric
            }
            scraperModel.DINNumber = RemoveLeadingZeros(parts.DinTypeCode);
            scraperModel.Diameter = String.IsNullOrEmpty(parts.Diameter) ? 0m : Convert.ToDecimal(parts.Diameter);
            scraperModel.Quality = parts.StrengthClass == "00" ? null : parts.StrengthClass;
            scraperModel.LengthMM = parts.Length;
            scraperModel.Quality=GetQuality(scraperModel.Quality);
            //scraperModel.Surface= GetSurface(parts.MaterialCode);
            scraperModel.Quality= RemoveLeadingZeros(scraperModel.Quality);
            scraperModel.LengthMM = RemoveLeadingZeros(scraperModel.LengthMM);
            var result=await ScraperResults(scraperModel);
            return View("StartScraping", result);



        }

        public virtual async Task<ScraperResults> ScraperResults(ScraperModel model)
        {
            if (ModelState.IsValid)
            {
                var dinNumber = model.DINNumber;
                Stopwatch stop = new Stopwatch();
                stop.Start();
                var kouboutResults = await ScrapeKoubal(model);
                stop.Stop();
                var kouboutTime = stop.ElapsedMilliseconds / 1000;
                
                var koubout = kouboutResults.FirstOrDefault() ?? new Dictionary<string, string>();
                
                var results = new ScraperResults
                {
                    Kobout = kouboutResults,
                    Schaefer = new(),
                    KoboutTimeTaken = kouboutTime,
                    SchaeferTimeTaken = 0
                };
                
                var oldList = kouboutResults.ToList();
                if (koubout.Any())
                {
                    kouboutResults.Remove(kouboutResults.Last());
                    results.Kobout = oldList;
                }
                await ExportScrapedResultsToExcel(kouboutResults, new List<Dictionary<string, string>>(), model);

                return results;


            }
            else
            {
                var errors = String.Join(",", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage + " | " + e.Exception?.Message)
                .ToList());
                return null;
            }
        }
        public ProductCodeParts Parse(string code)
        {
            if (string.IsNullOrWhiteSpace(code) || code.Length < 14)
                throw new ArgumentException("Invalid product code");

            var result = new ProductCodeParts
            {
                // 1–2
                MaterialCode = code.Substring(0, 2),

                // 3–6
                DinTypeCode = code.Substring(2, 4),

                // 7–8
                StrengthClass = code.Substring(6, 2)
            };

            string dimPart = code.Substring(8, 6); // positions 9–14
            string dinType = result.DinTypeCode;

            // --------------------------------------------------
            // IMPERIAL (DIN/Type contains letter)
            // --------------------------------------------------
            if (dinType.Any(char.IsLetter) &&
                Regex.IsMatch(dinType, "[CFBWXY]"))
            {
                // Look for slash in positions 10,11,12 (relative to full code)
                int slashIndex = code.IndexOf('/', 9, 3);

                int diameterLength;
                if (slashIndex != -1)
                {
                    // Diameter includes slash
                    diameterLength = slashIndex - 8 + 1;
                }
                else
                {
                    // No slash → assume 3 chars diameter
                    diameterLength = 3;
                }

                result.Diameter = dimPart.Substring(0, diameterLength);
                result.Length = dimPart.Substring(diameterLength);

                result.Notes = "Imperial product";
            }

            // --------------------------------------------------
            // NORD
            // --------------------------------------------------
            else if (dinType == "NORD")
            {
                result.Diameter = dimPart.Substring(2, 2); // positions 11–12
                result.Length = null;

                result.Notes = $"Washer Type: {dimPart.Substring(0, 2)}";
            }

            // --------------------------------------------------
            // TERASSE
            // --------------------------------------------------
            else if (dinType == "TERA") // assuming TERASSE mapped to TERA
            {
                result.Diameter = result.StrengthClass; // positions 7–8
                result.Length = dimPart.Substring(0, 4); // 9–12

                result.Notes = "Terrace screw";
            }

            // --------------------------------------------------
            // NUT / WASHER (example DIN checks)
            // --------------------------------------------------
            else if (IsNutOrWasher(dinType))
            {
                result.Diameter = dimPart.Substring(0, 4).TrimEnd('0');
                result.Length = null;

                result.Notes = "Nut or Washer";
            }

            // --------------------------------------------------
            // STANDARD METRIC
            // --------------------------------------------------
            else
            {
                result.Diameter = dimPart.Substring(0, 2);   // 9–10
                result.Length = dimPart.Substring(2, 4);     // 11–14

                result.Notes = "Standard metric";
            }

            return result;
        }

        private static bool IsNutOrWasher(string dinType)
        {
            // Customize this list as needed
            string[] nutWasherTypes =
            {
            "DIN934", "DIN125", "DIN9021", "DIN439"
        };

            return nutWasherTypes.Any(dinType.Contains);
        }
        private string RemoveLeadingZeros(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return value;

            var trimmed = value.TrimStart('0');
            return trimmed.Length == 0 ? "0" : trimmed;
        }
        public string GetQuality(string quality)
        {
            if(String.IsNullOrEmpty(quality))
            {
                return quality;
            }
            string? stdQuality = "";

            switch (quality)
            {
                case "08":
                    // logic for 8.8
                    stdQuality = "8.8";
                    break;

                case "10":
                    // logic for 10.9
                    stdQuality = "10.9";
                    break;

                case "12":
                    // logic for 12.9
                    stdQuality = "12.9";
                    break;

                case "04":
                    // no quality
                    stdQuality = "4.6";
                    break;

                default:
                    // unknown quality
                    stdQuality = null;
                    break;
            }
            return stdQuality;
        }
        public string GetSurface(string quality)
        {
            if (String.IsNullOrEmpty(quality))
            {
                return quality;
            }
            string? stdQuality = "";

            switch (quality)
            {
                case "01":
                    // logic for 8.8
                    stdQuality = "plain";
                    break;

                case "02":
                    // logic for 10.9
                    stdQuality = "zinc plated";
                    break;

                case "03":
                    // logic for 12.9
                    stdQuality = "hot dip galvanized";
                    break;

                default:
                    // unknown quality
                    stdQuality = null;
                    break;
            }
            return stdQuality;
        }


    }
}
