using System.Collections.Generic;
using NzbDrone.Common.Messaging;

namespace NzbDrone.Core.Movies.Events
{
    public class MovieUpdatedEvent : IEvent
    {
        public Movie Movie { get; private set; }

        public IReadOnlyCollection<MediaCover.MediaCover> PreviousImages { get; }

        public MovieUpdatedEvent(Movie movie, IReadOnlyCollection<MediaCover.MediaCover> previousImages = null)
        {
            Movie = movie;
            PreviousImages = previousImages;
        }
    }
}
