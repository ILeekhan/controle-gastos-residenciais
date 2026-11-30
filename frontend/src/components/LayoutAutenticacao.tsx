import { ReactNode } from 'react';
import { Estilos } from '../tema';

interface Props {
  estilos: Estilos;
  modoEscuro: boolean;
  setModoEscuro: (v: boolean) => void;
  titulo: string;
  children: ReactNode;
}

/** Moldura das telas públicas (login, cadastro, 2FA). */
export default function LayoutAutenticacao({ estilos, modoEscuro, setModoEscuro, titulo, children }: Props) {
  return (
    <div style={estilos.container}>
      <div style={estilos.cabecalho}>
        <h1 style={estilos.titulo}>Controle de Gastos Residenciais</h1>
        <button style={estilos.botaoTema} onClick={() => setModoEscuro(!modoEscuro)}>
          {modoEscuro ? '☀️ Modo Claro' : '🌙 Modo Escuro'}
        </button>
      </div>
      <div style={estilos.containerEstreito}>
        <div style={estilos.cartao}>
          <h2 style={{ ...estilos.subtitulo, fontSize: '1.3rem' }}>{titulo}</h2>
          {children}
        </div>
      </div>
    </div>
  );
}
