const brandSymbolUrl = new URL("../../assets/anybyte-logo.svg", import.meta.url)
  .href;

export function Brand({ symbolOnly = false }: { symbolOnly?: boolean }) {
  return (
    <span className="brand">
      <img
        className="brand-symbol"
        src={brandSymbolUrl}
        width={564}
        height={376}
        alt=""
        aria-hidden="true"
      />
      {!symbolOnly && (
        <span>
          anybyte<span className="brand-dot">.</span>
        </span>
      )}
    </span>
  );
}
