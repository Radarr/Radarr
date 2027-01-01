import { createSelector } from 'reselect';
import AppState from 'App/State/AppState';
import selectShowRatings from 'Store/Selectors/selectShowRatings';
import { hideRatingOptions } from 'Utilities/Movie/ratings';

const selectPosterOptions = createSelector(
  (state: AppState) => state.movieIndex.posterOptions,
  selectShowRatings,
  (posterOptions, showRatings) => hideRatingOptions(posterOptions, showRatings)
);

export default selectPosterOptions;
