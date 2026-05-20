using FakturaAutomation.Application.Contracts;
using Microsoft.Graph.Models;


// Umut
namespace FakturaAutomation.Infrastructure.Email
{
    /// <summary>
    /// Reads invoice PDFs from Microsoft Graph mail attachments.
    /// </summary>
    public sealed class GraphMailReaderService : IInvoiceMailReader
    {
        public async Task<IReadOnlyList<byte[]>> FetchInvoicePdfsAsync(CancellationToken ct)
        {
            var graphClient = MailAuthHelper.CreateClient();
            var pdfs = new List<byte[]>();

            var mails = await graphClient.Me.Messages.GetAsync(r =>
            {
                r.QueryParameters.Top = 50;
                r.QueryParameters.Expand = new[] { "attachments" };
            }, ct);

            if (mails?.Value is null)
            {
                return pdfs;
            }

            foreach (var mail in mails.Value)
            {
                if (mail.Attachments is null)
                {
                    continue;
                }

                foreach (var att in mail.Attachments)
                {
                    // Only return binary PDF attachments to avoid non-invoice files.
                    if (att is FileAttachment file &&
                        file.ContentBytes is not null &&
                        file.Name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                    {
                        pdfs.Add(file.ContentBytes);
                    }
                }
            }

            return pdfs;
        }
    }
}
