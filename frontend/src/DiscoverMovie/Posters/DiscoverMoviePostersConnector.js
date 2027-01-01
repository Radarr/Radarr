import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import createUISettingsSelector from 'Store/Selectors/createUISettingsSelector';
import selectShowRatings from 'Store/Selectors/selectShowRatings';
import { hideRatingOptions, hideRatingSortKey } from 'Utilities/Movie/ratings';
import DiscoverMoviePosters from './DiscoverMoviePosters';

function createMapStateToProps() {
  return createSelector(
    (state, { sortKey }) => sortKey,
    (state) => state.discoverMovie.posterOptions,
    createUISettingsSelector(),
    selectShowRatings,
    createDimensionsSelector(),
    (sortKey, posterOptions, uiSettings, showRatings, dimensions) => {
      return {
        sortKey: hideRatingSortKey(sortKey, showRatings),
        posterOptions: hideRatingOptions(posterOptions, showRatings),
        showRelativeDates: uiSettings.showRelativeDates,
        shortDateFormat: uiSettings.shortDateFormat,
        timeFormat: uiSettings.timeFormat,
        isSmallScreen: dimensions.isSmallScreen
      };
    }
  );
}

export default connect(createMapStateToProps)(DiscoverMoviePosters);
