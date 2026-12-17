type FavoriteButtonProps = {
    isFavorite: boolean;
    onToggle: () => void;
};

export function FavoriteButton({ isFavorite, onToggle }: FavoriteButtonProps) {
    const label = isFavorite ? 'Usuń z ulubionych' : 'Dodaj do ulubionych';

    return (
        <button
            type="button"
            className={`favorite-button${isFavorite ? ' favorite-button--active' : ''}`}
            aria-pressed={isFavorite}
            aria-label={label}
            title={label}
            onClick={onToggle}
        >
            {isFavorite ? '★' : '☆'}
        </button>
    );
}
