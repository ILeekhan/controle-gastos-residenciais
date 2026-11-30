interface Props {
  nome: string;
  url: string | null;
  tamanho?: number;
}

/** Foto de perfil redonda; sem foto, exibe as iniciais do nome. */
export default function Avatar({ nome, url, tamanho = 40 }: Props) {
  const iniciais = nome
    .split(' ')
    .filter(Boolean)
    .map((p) => p[0])
    .filter((_, i, arr) => i === 0 || i === arr.length - 1)
    .join('')
    .toUpperCase();

  const base = {
    width: tamanho,
    height: tamanho,
    borderRadius: '50%',
    flexShrink: 0,
  };

  if (url) {
    return <img src={url} alt={`Foto de ${nome}`} style={{ ...base, objectFit: 'cover' }} />;
  }
  return (
    <div
      aria-label={`Iniciais de ${nome}`}
      style={{
        ...base,
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        backgroundColor: '#3b82f6',
        color: 'white',
        fontWeight: 600,
        fontSize: tamanho * 0.4,
      }}
    >
      {iniciais || '?'}
    </div>
  );
}
