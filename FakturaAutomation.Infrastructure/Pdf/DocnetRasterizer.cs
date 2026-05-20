using Docnet.Core;
using Docnet.Core.Models;
using FakturaAutomation.Application.Contracts;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Processing;

// Jakob
namespace FakturaAutomation.Infrastructure.Pdf
{
    /// <summary>
    /// PDF rasterizer implementation based on Docnet.
    ///
    /// Converts PDF pages into PNG images (Base64 encoded),
    /// optimized for OCR / text extraction.
    /// </summary>
    public sealed class DocnetRasterizer : IPdfRasterizer
    {
        // Target resolution for A4 pages (~300 DPI).
        // Higher resolution improves OCR accuracy at the cost of memory and CPU.
        private const int TargetWidth = 2480;
        private const int TargetHeight = 3508;

        /// <summary>
        /// Rasterizes a PDF file into a collection of PNG images (Base64).
        ///
        /// - Each page is rendered at a fixed resolution
        /// - Images are post-processed to improve OCR quality
        /// - Processing stops after <paramref name="maxPages"/> pages
        /// </summary>
        /// <param name="pdfPath">Absolute path to the PDF file</param>
        /// <param name="maxPages">Maximum number of pages to rasterize</param>
        /// <param name="ct">Cancellation token</param>
        /// <returns>
        /// A read-only list of Base64 encoded PNG images,
        /// one per processed PDF page.
        /// </returns>
        public Task<IReadOnlyList<string>> RasterizeToPngBase64Async(
            string pdfPath,
            int maxPages,
            CancellationToken ct)
        {
            // Fail fast if the PDF file does not exist.
            if (!File.Exists(pdfPath))
                throw new FileNotFoundException("PDF ikke fundet.", pdfPath);

            // Initialize Docnet native library.
            // DocLib.Instance manages unmanaged PDF resources.
            using var lib = DocLib.Instance;

            // Open the PDF document with the desired page dimensions.
            using var docReader = lib.GetDocReader(
                pdfPath,
                new PageDimensions(TargetWidth, TargetHeight));

            // Determine how many pages we are going to process.
            var totalPages = docReader.GetPageCount();
            var pageCount = Math.Min(maxPages, totalPages);

            // If the PDF has no pages (or maxPages == 0), return immediately.
            if (pageCount <= 0)
                return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());

            // Pre-allocate list capacity to avoid resizing.
            var results = new List<string>(pageCount);

            // Process each page sequentially.
            for (int i = 0; i < pageCount; i++)
            {
                // Respect cancellation between pages.
                ct.ThrowIfCancellationRequested();

                // Open a reader for the current page.
                using var pageReader = docReader.GetPageReader(i);

                // Render the page into raw BGRA pixel data.
                var raw = pageReader.GetImage();

                // Retrieve actual page dimensions.
                var width = pageReader.GetPageWidth();
                var height = pageReader.GetPageHeight();

                // Optional debug output to verify rendering resolution.
                Console.WriteLine($"[PDF DEBUG] Page {i} -> {width}x{height} pixels");

                // Load raw pixel data into an ImageSharp image.
                using Image<Bgra32> img = Image.LoadPixelData<Bgra32>(
                    raw, width, height);

                // Apply image processing steps to improve OCR accuracy.
                img.Mutate(x =>
                {
                    // Ensure transparent areas are white.
                    x.BackgroundColor(Color.White);

                    // Remove color information.
                    x.Grayscale();

                    // Increase brightness to lighten text background.
                    x.Brightness(1.5f);

                    // Increase contrast to sharpen text edges.
                    x.Contrast(1.25f);
                });

                // Encode the image as PNG in memory.
                using var ms = new MemoryStream();
                img.Save(
                    ms,
                    new PngEncoder
                    {
                        CompressionLevel = PngCompressionLevel.DefaultCompression
                    });

                // Store the image as a Base64 string.
                results.Add(Convert.ToBase64String(ms.ToArray()));
            }

            // Wrap synchronous work in a completed Task.
            return Task.FromResult<IReadOnlyList<string>>(results);
        }
    }
}
