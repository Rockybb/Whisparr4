using System;
using System.Linq;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.DecisionEngine.Specifications.Search
{
    public class SingleEpisodeSearchMatchSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly Logger _logger;

        public SingleEpisodeSearchMatchSpecification(Logger logger)
        {
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteEpisode remoteEpisode, ReleaseDecisionInformation information)
        {
            var searchCriteria = information.SearchCriteria;

            if (searchCriteria == null)
            {
                return DownloadSpecDecision.Accept();
            }

            if (searchCriteria is SingleEpisodeSearchCriteria singleEpisodeSpec)
            {
                return IsSatisfiedBy(remoteEpisode, singleEpisodeSpec);
            }

            return DownloadSpecDecision.Accept();
        }

        private DownloadSpecDecision IsSatisfiedBy(RemoteEpisode remoteEpisode, SingleEpisodeSearchCriteria singleEpisodeSpec)
        {
            // Check if we matched by external ID
            if (!singleEpisodeSpec.ExternalId.IsNullOrWhiteSpace() &&
                !remoteEpisode.ParsedEpisodeInfo.ExternalId.IsNullOrWhiteSpace() &&
                string.Equals(singleEpisodeSpec.ExternalId, remoteEpisode.ParsedEpisodeInfo.ExternalId, StringComparison.OrdinalIgnoreCase))
            {
                _logger.Debug("Release matched by external ID: {0}", singleEpisodeSpec.ExternalId);
                return DownloadSpecDecision.Accept();
            }

            var performerMatched = PerformerMatches(remoteEpisode, singleEpisodeSpec);

            if (!singleEpisodeSpec.ReleaseDate.HasValue)
            {
                if (performerMatched)
                {
                    _logger.Debug("Release matched by performer: {0}", remoteEpisode.ParsedEpisodeInfo.ReleaseTitle);
                    return DownloadSpecDecision.Accept();
                }

                _logger.Debug("Searched episode has no release date, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.NoEpisodeReleaseDate, "No Episode Release Date");
            }

            var releaseDate = singleEpisodeSpec.ReleaseDate.Value.ToString(Episode.AIR_DATE_FORMAT);

            if (releaseDate != remoteEpisode.ParsedEpisodeInfo.AirDate)
            {
                // Release date did not match. When the search was performer based, accept the
                // release if one of the searched performers appears in the release title.
                if (performerMatched)
                {
                    _logger.Debug("Release date did not match but performer did, accepting: {0}", remoteEpisode.ParsedEpisodeInfo.ReleaseTitle);
                    return DownloadSpecDecision.Accept();
                }

                _logger.Debug("Release date does not match searched episode, skipping.");
                return DownloadSpecDecision.Reject(DownloadRejectionReason.WrongEpisode, "Wrong Episode");
            }

            // if (!remoteEpisode.ParsedEpisodeInfo.EpisodeNumbers.Any())
            // {
            //     _logger.Debug("Full season result during single episode search, skipping.");
            //     return Decision.Reject("Full season pack");
            // }

            // if (!remoteEpisode.ParsedEpisodeInfo.EpisodeNumbers.Contains(singleEpisodeSpec.EpisodeNumber))
            // {
            //     _logger.Debug("Episode number does not match searched episode number, skipping.");
            //     return Decision.Reject("Wrong episode");
            // }

            return DownloadSpecDecision.Accept();
        }

        private static readonly Regex TokenSplit = new Regex(@"[^a-z0-9]+", RegexOptions.Compiled);

        private static bool PerformerMatches(RemoteEpisode remoteEpisode, SingleEpisodeSearchCriteria singleEpisodeSpec)
        {
            if (singleEpisodeSpec.Performers == null || !singleEpisodeSpec.Performers.Any())
            {
                return false;
            }

            var releaseTitle = remoteEpisode.ParsedEpisodeInfo?.ReleaseTitle;

            if (releaseTitle.IsNullOrWhiteSpace())
            {
                return false;
            }

            var releaseTokens = Tokenize(releaseTitle);

            if (releaseTokens.Length == 0)
            {
                return false;
            }

            return singleEpisodeSpec.Performers
                .Where(p => !p.IsNullOrWhiteSpace())
                .Any(p => PerformerInTokens(releaseTokens, p));
        }

        private static bool PerformerInTokens(string[] releaseTokens, string performer)
        {
            var performerTokens = Tokenize(performer);

            if (performerTokens.Length == 0)
            {
                return false;
            }

            // Whole name concatenated into a single release token, e.g. "MiaSmith".
            var joined = string.Concat(performerTokens);

            if (releaseTokens.Contains(joined))
            {
                return true;
            }

            // Performer tokens appearing as a contiguous run of whole tokens, so "mia"
            // matches the token "mia" but not a substring of "miami".
            for (var i = 0; i + performerTokens.Length <= releaseTokens.Length; i++)
            {
                var allMatch = true;

                for (var j = 0; j < performerTokens.Length; j++)
                {
                    if (releaseTokens[i + j] != performerTokens[j])
                    {
                        allMatch = false;
                        break;
                    }
                }

                if (allMatch)
                {
                    return true;
                }
            }

            return false;
        }

        private static string[] Tokenize(string value)
        {
            return TokenSplit.Split(value.ToLowerInvariant())
                .Where(t => t.Length > 0)
                .ToArray();
        }
    }
}
