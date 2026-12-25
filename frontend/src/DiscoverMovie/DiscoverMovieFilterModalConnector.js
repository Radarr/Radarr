import { connect } from 'react-redux';
import { createSelector } from 'reselect';
import FilterModal from 'Components/Filter/FilterModal';
import { setListMovieFilter } from 'Store/Actions/discoverMovieActions';
import selectShowRatings from 'Store/Selectors/selectShowRatings';
import { getHiddenRatingKeys } from 'Utilities/Movie/ratings';

function createMapStateToProps() {
  return createSelector(
    (state) => state.discoverMovie.items,
    (state) => state.discoverMovie.filterBuilderProps,
    selectShowRatings,
    (sectionItems, filterBuilderProps, showRatings) => {
      return {
        sectionItems,
        filterBuilderProps,
        hiddenFilterKeys: getHiddenRatingKeys(showRatings),
        customFilterType: 'discoverMovie'
      };
    }
  );
}

const mapDispatchToProps = {
  dispatchSetFilter: setListMovieFilter
};

export default connect(createMapStateToProps, mapDispatchToProps)(FilterModal);
