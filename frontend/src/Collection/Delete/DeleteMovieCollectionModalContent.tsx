import { orderBy } from 'lodash';
import React, { useCallback, useMemo, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import AppState from 'App/State/AppState';
import FormGroup from 'Components/Form/FormGroup';
import FormInputGroup from 'Components/Form/FormInputGroup';
import FormLabel from 'Components/Form/FormLabel';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { inputTypes, kinds } from 'Helpers/Props';
import { setDeleteOption } from 'Store/Actions/movieActions';
import { deleteMovieCollections } from 'Store/Actions/movieCollectionActions';
import { InputChanged } from 'typings/inputs';
import formatBytes from 'Utilities/Number/formatBytes';
import translate from 'Utilities/String/translate';
import styles from './DeleteMovieCollectionModalContent.css';

export interface DeleteMovieCollectionModalContentProps {
  collectionIds: number[];
  onModalClose: () => void;
}

function DeleteMovieCollectionModalContent({
  collectionIds,
  onModalClose,
}: DeleteMovieCollectionModalContentProps) {
  const dispatch = useDispatch();

  const { addImportExclusion } = useSelector(
    (state: AppState) => state.movies.deleteOptions
  );
  const allMovies = useSelector((state: AppState) => state.movies.items);
  const allCollections = useSelector(
    (state: AppState) => state.movieCollections.items
  );

  const [deleteFiles, setDeleteFiles] = useState(false);

  const collections = useMemo(() => {
    const selectedCollections = allCollections.filter(({ id }) =>
      collectionIds.includes(id)
    );

    return orderBy(selectedCollections, ['sortTitle']).map(
      ({ id, title, tmdbId }) => ({
        id,
        title,
        movies: orderBy(
          allMovies.filter(({ collection }) => collection?.tmdbId === tmdbId),
          ['sortTitle']
        ),
      })
    );
  }, [collectionIds, allCollections, allMovies]);

  const { movieIds, totalMovieFileCount, totalSizeOnDisk } = useMemo(() => {
    return collections
      .flatMap(({ movies }) => movies)
      .reduce(
        (acc, { id, statistics }) => {
          acc.movieIds.push(id);
          acc.totalMovieFileCount += statistics?.movieFileCount ?? 0;
          acc.totalSizeOnDisk += statistics?.sizeOnDisk ?? 0;

          return acc;
        },
        {
          movieIds: [] as number[],
          totalMovieFileCount: 0,
          totalSizeOnDisk: 0,
        }
      );
  }, [collections]);

  const handleDeleteFilesChange = useCallback(
    ({ value }: InputChanged<boolean>) => {
      setDeleteFiles(value);
    },
    []
  );

  const handleDeleteOptionChange = useCallback(
    ({ name, value }: InputChanged<boolean>) => {
      dispatch(setDeleteOption({ [name]: value }));
    },
    [dispatch]
  );

  const handleDeletePress = useCallback(() => {
    dispatch(
      deleteMovieCollections({
        collectionIds,
        movieIds,
        deleteFiles,
        addImportExclusion,
      })
    );

    onModalClose();
  }, [
    collectionIds,
    movieIds,
    deleteFiles,
    addImportExclusion,
    dispatch,
    onModalClose,
  ]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('DeleteSelectedCollections')}</ModalHeader>

      <ModalBody>
        <FormGroup>
          <FormLabel>{translate('AddListExclusion')}</FormLabel>

          <FormInputGroup
            type={inputTypes.CHECK}
            name="addImportExclusion"
            value={addImportExclusion}
            helpText={translate('AddListExclusionMovieHelpText')}
            onChange={handleDeleteOptionChange}
          />
        </FormGroup>

        <FormGroup>
          <FormLabel>{translate('DeleteMovieFolders')}</FormLabel>

          <FormInputGroup
            type={inputTypes.CHECK}
            name="deleteFiles"
            value={deleteFiles}
            helpText={translate('DeleteMovieFoldersHelpText')}
            kind="danger"
            onChange={handleDeleteFilesChange}
          />
        </FormGroup>

        <div className={styles.message}>
          {translate(
            deleteFiles
              ? 'DeleteSelectedCollectionsWithFilesMessageText'
              : 'DeleteSelectedCollectionsMessageText',
            { count: collections.length, movieCount: movieIds.length }
          )}
        </div>

        <ul>
          {collections.map(({ id, title, movies }) => (
            <li key={id}>
              {title}

              <ul>
                {movies.map((movie) => (
                  <li key={movie.id}>
                    {movie.title}

                    {deleteFiles ? (
                      <span className={styles.path}>{movie.path}</span>
                    ) : null}
                  </li>
                ))}
              </ul>
            </li>
          ))}
        </ul>

        {deleteFiles && totalMovieFileCount ? (
          <div className={styles.deleteFilesMessage}>
            {translate('DeleteMovieFolderMovieCount', {
              movieFileCount: totalMovieFileCount,
              size: formatBytes(totalSizeOnDisk),
            })}
          </div>
        ) : null}
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <Button kind={kinds.DANGER} onPress={handleDeletePress}>
          {translate('Delete')}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default DeleteMovieCollectionModalContent;
