using System;
using System.Collections.Generic;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SingleEpisodeSearchCriteria : SearchCriteriaBase
    {
        public SingleEpisodeSearchCriteria()
        {
            Performers = new List<string>();
        }

        public string EpisodeTitle { get; set; }
        public DateOnly? ReleaseDate { get; set; }

        // Convenience accessor for the primary performer, kept for backwards compatibility.
        public string Performer { get; set; }

        // All performers on the scene, used for performer based searching and matching.
        public List<string> Performers { get; set; }

        public string ExternalId { get; set; }

        public override string ToString()
        {
            return string.Format("[{0} : {1} - {2}]", Series.Title, Performer, EpisodeTitle);
        }
    }
}
