import { ReactNode } from 'react';
import { Estilos } from '../tema';

interface Props {
  estilos: Estilos;
  modoEscuro: boolean;
  setModoEscuro: (v: boolean) => void;
  titulo: string;
  subtitulo?: string;
  children: ReactNode;
}

/** Moldura das telas públicas (login, cadastro, 2FA): tudo centralizado na vertical e na horizontal. */
export default function LayoutAutenticacao({ estilos, modoEscuro, setModoEscuro, titulo, subtitulo, children }: Props) {
  return (
    <div style={estilos.telaCentralizada}>
      <button
        style={{ ...estilos.botaoTema, position: 'absolute', top: 16, right: 16 }}
        onClick={() => setModoEscuro(!modoEscuro)}
      >
        {modoEscuro ? '☀️ Modo Claro' : '🌙 Modo Escuro'}
      </button>

      <div style={{ ...estilos.containerEstreito, textAlign: 'center', marginBottom: '20px' }}>
        <div style={estilos.marca} aria-hidden="true">💜</div>
        <h1 style={{ ...estilos.titulo, display: 'inline-block' }}>Controle de Gastos Residenciais</h1>
      </div>

      <main style={estilos.containerEstreito}>
        <div style={{ ...estilos.cartao, padding: '28px 26px', marginBottom: 0 }}>
          <h2 style={{ ...estilos.subtitulo, fontSize: '1.4rem', textAlign: 'center', marginBottom: subtitulo ? '4px' : '20px' }}>
            {titulo}
          </h2>
          {subtitulo && (
            <p style={{ ...estilos.textoSuave, textAlign: 'center', marginTop: 0, marginBottom: '20px' }}>{subtitulo}</p>
          )}
          {children}
        </div>
        <p style={{ ...estilos.textoSuave, textAlign: 'center', fontSize: '0.8rem', marginTop: '16px' }}>
          🔒 Seus dados pessoais (CPF, RG e telefone) são armazenados criptografados
        </p>
      </main>
    </div>
  );
}
