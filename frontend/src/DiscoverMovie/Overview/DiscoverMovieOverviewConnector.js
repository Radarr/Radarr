import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import createDimensionsSelector from 'Store/Selectors/createDimensionsSelector';
import selectShowRatings from 'Store/Selectors/selectShowRatings';
import DiscoverMovieOverview from './DiscoverMovieOverview';

function createMapStateToProps() {
  return createSelector(
    createDimensionsSelector(),
    selectShowRatings,
    (dimensions, showRatings) => {
      return {
        isSmallScreen: dimensions.isSmallScreen,
        showRatings
      };
    }
  );
}

export default connect(createMapStateToProps)(DiscoverMovieOverview);
