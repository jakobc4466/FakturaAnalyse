using Azure.Identity;
using Microsoft.Graph;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


// Umut
namespace FakturaAutomation.Infrastructure.Email
{
    /// <summary>
    /// Creates Microsoft Graph clients using interactive browser authentication.
    /// </summary>
    internal static class MailAuthHelper
    {
        public static GraphServiceClient CreateClient()
        {
            var tenantId = "dac21425-28d6-4856-8605-694ec4e01b69";
            var clientId = "d55629c1-b3ce-4a4d-8e6b-0c76fcca1056";


            var credential = new InteractiveBrowserCredential(new InteractiveBrowserCredentialOptions
            {
                TenantId = tenantId,
                ClientId = clientId,
                RedirectUri = new Uri("http://localhost")
            });

            string[] scopes = { "User.Read", "Mail.Read" };

            return new GraphServiceClient(credential, scopes);
       }
    }
}
