import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import { setListMovieTableOption } from 'Store/Actions/discoverMovieActions';
import selectShowRatings from 'Store/Selectors/selectShowRatings';
import DiscoverMovieHeader from './DiscoverMovieHeader';

function createMapStateToProps() {
  return createSelector(
    selectShowRatings,
    (showRatings) => {
      return {
        showRatings
      };
    }
  );
}

function createMapDispatchToProps(dispatch, props) {
  return {
    onTableOptionChange(payload) {
      dispatch(setListMovieTableOption(payload));
    }
  };
}

export default connect(createMapStateToProps, createMapDispatchToProps)(DiscoverMovieHeader);
