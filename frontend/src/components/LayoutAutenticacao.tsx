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
        <div style={estilos.marca} aria-hidden="true">
          {/* Símbolo de finanças: gráfico de barras em alta com moeda (R$) */}
          <svg width="44" height="44" viewBox="0 0 44 44" fill="none">
            <rect x="5" y="25" width="7" height="13" rx="1.8" fill="#5e3592" />
            <rect x="15" y="18" width="7" height="20" rx="1.8" fill="#7b4bb7" />
            <rect x="25" y="11" width="7" height="27" rx="1.8" fill="#9b6bd3" />
            <path d="M5 19 L14 12.5 L21 15.5 L34 5.5" stroke="#4a2878" strokeWidth="2.6" strokeLinecap="round" strokeLinejoin="round" />
            <path d="M28.5 5 H34.5 V11" stroke="#4a2878" strokeWidth="2.6" strokeLinecap="round" strokeLinejoin="round" />
            <circle cx="33.5" cy="32.5" r="9" fill="#fffaf0" stroke="#4a2878" strokeWidth="2" />
            <text x="33.5" y="36.3" textAnchor="middle" fontSize="10.5" fontWeight="800" fill="#4a2878" fontFamily="Arial, sans-serif">$</text>
          </svg>
        </div>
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
