import { validarFoto } from './validacoes';

const LADO_MAXIMO = 512;

/**
 * Redesenha a foto em um canvas antes do envio. Isso:
 * - remove TODOS os metadados (EXIF com localização GPS, modelo do celular, data);
 * - aplica a rotação correta de fotos tiradas no celular;
 * - reduz a imagem para no máximo 512 px (envio mais rápido, menos dados guardados).
 * A API também remove metadados, como segunda camada de proteção.
 */
export async function prepararFoto(arquivo: File): Promise<File> {
  const problema = validarFoto(arquivo);
  if (problema) throw new Error(problema);

  let bitmap: ImageBitmap;
  try {
    bitmap = await createImageBitmap(arquivo);
  } catch {
    throw new Error('Não foi possível ler a imagem. Tente outro arquivo.');
  }

  const escala = Math.min(1, LADO_MAXIMO / Math.max(bitmap.width, bitmap.height));
  const canvas = document.createElement('canvas');
  canvas.width = Math.round(bitmap.width * escala);
  canvas.height = Math.round(bitmap.height * escala);
  const ctx = canvas.getContext('2d');
  if (!ctx) throw new Error('Seu navegador não permite processar a imagem.');
  ctx.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
  bitmap.close();

  const blob = await new Promise<Blob | null>((ok) => canvas.toBlob(ok, 'image/jpeg', 0.9));
  if (!blob) throw new Error('Não foi possível processar a imagem.');
  return new File([blob], 'foto.jpg', { type: 'image/jpeg' });
}
