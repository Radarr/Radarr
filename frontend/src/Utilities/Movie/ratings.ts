// Helpers that hide the TMDb, IMDb, Rotten Tomatoes and Trakt ratings when the Show Ratings UI setting is off.

// Column, sort and filter names of the ratings and their vote counts.
const ratingKeys = [
  'tmdbRating',
  'imdbRating',
  'rottenTomatoesRating',
  'traktRating',
  'tmdbVotes',
  'imdbVotes',
  'traktVotes',
];

const noHiddenKeys: string[] = [];

export function isHiddenRatingKey(key: string, showRatings: boolean) {
  return !showRatings && ratingKeys.includes(key);
}

export function getHiddenRatingKeys(showRatings: boolean) {
  return showRatings ? noHiddenKeys : ratingKeys;
}

export function hideRatingOptions<T extends object>(
  options: T,
  showRatings: boolean
): T {
  if (showRatings) {
    return options;
  }

  return {
    ...options,
    showTmdbRating: false,
    showImdbRating: false,
    showRottenTomatoesRating: false,
    showTraktRating: false,
  };
}

// Poster info shows the value of the current sort, so a rating sort shows nothing when ratings are hidden.
export function hideRatingSortKey(sortKey: string, showRatings: boolean) {
  return isHiddenRatingKey(sortKey, showRatings) ? '' : sortKey;
}
