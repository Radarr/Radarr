import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import selectShowRatings from 'Store/Selectors/selectShowRatings';
import DiscoverMovieRow from './DiscoverMovieRow';

function createMapStateToProps() {
  return createSelector(
    (state) => state.settings.ui.item.movieRuntimeFormat,
    selectShowRatings,
    createDimensionsSelector(),
    (movieRuntimeFormat, showRatings, dimensions) => {
      return {
        movieRuntimeFormat,
        showRatings,
        isSmallScreen: dimensions.isSmallScreen
      };
    }
  );
}

export default connect(createMapStateToProps)(DiscoverMovieRow);
