import './ui.css';

type SourceLinkProps = {
    label: string;
    url: string;
};

export function SourceLink({ label, url }: SourceLinkProps) {
    return (
        <a className="source-link" href={url} target="_blank" rel="noopener">
            Źródło: {label} ↗
        </a>
    );
}
