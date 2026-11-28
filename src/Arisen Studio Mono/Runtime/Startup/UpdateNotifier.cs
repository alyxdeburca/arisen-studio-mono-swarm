using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using ArisenStudio.Constants;
using ArisenStudio.Extensions;

namespace ArisenStudio.Runtime.Startup
{
    /// <summary>
    /// Outcome of one update check. <see cref="NoticeNeeded" /> is true only when the feed version is newer than the
    /// running version. <see cref="Error" /> is set when the check could not be completed; it is for the log, not a dialog.
    /// </summary>
    public sealed class UpdateCheckOutcome
    {
        public bool NoticeNeeded { get; set; }

        public string LatestVersion { get; set; }

        /// <summary>Null when the check completed (whether or not an update exists).</summary>
        public string Error { get; set; }
    }

    /// <summary>
    /// Notify-only update check. It downloads and parses the update feed and compares the version. It never downloads an
    /// installer, never starts a process and never runs elevated. Showing the notice is the caller's job
    /// (AppHost.UpdateAvailable, which the ribbon button already listens to). Clicking the notice opens
    /// <see cref="ReleasesPage" /> through the web-link helper, not the feed url.
    /// Old source: Extensions/UpdateExtensions.cs:68-99 (check at start, result handling), MainWindow.cs:224 (called after
    /// the internet check). Caller must run this only in normal mode, after the internet check, from the shell's Shown
    /// handler. Never call it from smoke mode.
    /// </summary>
    public static class UpdateNotifier
    {
        /// <summary>Whole-request timeout, from the start of the request to the end of the body.</summary>
        public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

        /// <summary>
        /// Page opened when the user clicks the notice. Same target as the old HeaderUpdate handler; the notice opens it
        /// through the open-web-link helper.
        /// </summary>
        public const string ReleasesPage = Urls.GitHubRepo + "releases/latest";

        /// <summary>
        /// User-Agent for the feed request. A dedicated value, not a browser claim.
        /// </summary>
        public const string UserAgent = "ArisenStudio-UpdateCheck";

        /// <summary>
        /// Downloads the feed (https only, 10 second timeout, size cap), parses it and compares it with
        /// <paramref name="runningVersion" />. Never throws. Redirects are refused, so the request cannot move to another
        /// address. Certificate errors fail the request (default validation, no override).
        /// </summary>
        /// <param name="runningVersion">Running assembly version text, for example "0.1.0.0".</param>
        /// <param name="cancellationToken">Cancels the request. A cancelled check returns an outcome with Error set.</param>
        public static async Task<UpdateCheckOutcome> CheckAsync(string runningVersion, CancellationToken cancellationToken)
        {
            UpdateCheckOutcome outcome = new UpdateCheckOutcome();
            try
            {
                Uri feed;
                if (!Uri.TryCreate(Urls.UpdateData, UriKind.Absolute, out feed) || feed.Scheme != Uri.UriSchemeHttps)
                {
                    outcome.Error = "The update feed address is not https.";
                    return outcome;
                }

                byte[] body = await DownloadCappedAsync(feed, cancellationToken).ConfigureAwait(false);
                UpdateFeedResult result = UpdateFeed.ParseBytes(body);
                if (!result.Accepted)
                {
                    outcome.Error = result.Error;
                    return outcome;
                }

                outcome.LatestVersion = result.Version;
                outcome.NoticeNeeded = UpdateVersion.Compare(runningVersion, result.Version) == VersionRelation.Newer;
                return outcome;
            }
            catch (Exception ex)
            {
                outcome.Error = "Unable to check for a new version: " + ex.Message;
                return outcome;
            }
        }

        private static async Task<byte[]> DownloadCappedAsync(Uri feed, CancellationToken cancellationToken)
        {
            using (CancellationTokenSource timer = new CancellationTokenSource(RequestTimeout))
            using (CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(timer.Token, cancellationToken))
            {
                using (HttpClient client = HttpExtensions.CreateStrictHttpClient(RequestTimeout, allowAutoRedirect: false))
                {
                    client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UserAgent);

                    using (HttpResponseMessage response = await client.GetAsync(feed, HttpCompletionOption.ResponseHeadersRead, linked.Token).ConfigureAwait(false))
                    {
                        response.EnsureSuccessStatusCode();

                        long? declared = response.Content.Headers.ContentLength;
                        if (declared.HasValue && declared.Value > UpdateFeed.MaxFeedBytes)
                        {
                            throw new InvalidDataException("The update feed is larger than the limit.");
                        }

                        using (Stream stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                        using (MemoryStream buffer = new MemoryStream())
                        {
                            byte[] chunk = new byte[8192];
                            int read;
                            while ((read = await stream.ReadAsync(chunk, 0, chunk.Length, linked.Token).ConfigureAwait(false)) > 0)
                            {
                                if (buffer.Length + read > UpdateFeed.MaxFeedBytes)
                                {
                                    throw new InvalidDataException("The update feed is larger than the limit.");
                                }

                                buffer.Write(chunk, 0, read);
                            }

                            return buffer.ToArray();
                        }
                    }
                }
            }
        }

    }
}
