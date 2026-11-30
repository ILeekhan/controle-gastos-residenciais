import { CSSProperties, useEffect, useState } from 'react';

/** Modo escuro persistido no navegador (mesmo comportamento da versão original). */
export function useModoEscuro(): [boolean, (v: boolean) => void] {
  const [modoEscuro, setModoEscuro] = useState<boolean>(() => {
    try {
      const salvo = localStorage.getItem('modoEscuro');
      return salvo ? JSON.parse(salvo) : false;
    } catch {
      return false;
    }
  });
  useEffect(() => {
    localStorage.setItem('modoEscuro', JSON.stringify(modoEscuro));
  }, [modoEscuro]);
  return [modoEscuro, setModoEscuro];
}

/** Garante a tipagem CSSProperties de cada estilo mantendo as chaves conhecidas. */
const definirEstilos = <T extends Record<string, CSSProperties>>(estilos: T): T => estilos;

/** Estilos responsivos compartilhados por todas as telas. */
export function criarEstilos(modoEscuro: boolean) {
  const borda = modoEscuro ? '#383c3f' : '#e5e7eb';
  return definirEstilos({
    container: {
      maxWidth: '1000px',
      width: '100%',
      margin: '0 auto',
      padding: '16px',
      boxSizing: 'border-box',
      fontFamily: 'Arial, sans-serif',
      backgroundColor: modoEscuro ? '#181a1b' : '#f3f4f6',
      color: modoEscuro ? '#e8e6e3' : '#2d3748',
      minHeight: '100vh',
      transition: 'all 0.3s ease',
    },
    containerEstreito: {
      maxWidth: '460px',
      margin: '0 auto',
      width: '100%',
    },
    cabecalho: {
      display: 'flex',
      flexDirection: 'row',
      justifyContent: 'space-between',
      alignItems: 'center',
      marginBottom: '24px',
      flexWrap: 'wrap',
      gap: '12px',
    },
    titulo: {
      color: modoEscuro ? '#f0f0f0' : '#2b3a55',
      margin: 0,
      fontSize: 'clamp(1.4rem, 4vw, 1.8rem)',
      lineHeight: '1.3',
    },
    subtitulo: { marginTop: 0, marginBottom: '16px', fontSize: '1.1rem' },
    botaoTema: {
      padding: '8px 14px',
      border: 'none',
      borderRadius: '6px',
      cursor: 'pointer',
      backgroundColor: modoEscuro ? '#3a3e42' : '#e2e8f0',
      color: modoEscuro ? '#f8f9fa' : '#2d3748',
      fontWeight: 500,
      fontSize: '0.95rem',
      whiteSpace: 'nowrap',
    },
    cartao: {
      backgroundColor: modoEscuro ? '#242729' : '#ffffff',
      padding: '18px',
      borderRadius: '10px',
      marginBottom: '22px',
      border: `1px solid ${borda}`,
      boxShadow: '0 1px 3px rgba(0,0,0,0.05)',
      width: '100%',
      boxSizing: 'border-box',
    },
    formulario: {
      display: 'flex',
      flexDirection: 'row',
      flexWrap: 'wrap',
      gap: '12px',
      alignItems: 'center',
    },
    formularioVertical: {
      display: 'flex',
      flexDirection: 'column',
      gap: '12px',
    },
    rotulo: {
      display: 'flex',
      flexDirection: 'column',
      gap: '4px',
      fontSize: '0.9rem',
      fontWeight: 500,
    },
    input: {
      flex: '1 1 180px',
      minWidth: '160px',
      padding: '10px 12px',
      border: `1px solid ${modoEscuro ? '#4a4e51' : '#d1d5db'}`,
      borderRadius: '6px',
      backgroundColor: modoEscuro ? '#2d3032' : '#ffffff',
      color: modoEscuro ? '#e8e6e3' : '#2d3748',
      fontSize: '0.95rem',
      boxSizing: 'border-box',
      fontWeight: 400,
    },
    // Campo em formulários verticais (rótulo acima): sem flex-basis, que numa coluna viraria altura
    campo: {
      width: '100%',
      padding: '10px 12px',
      border: `1px solid ${modoEscuro ? '#4a4e51' : '#d1d5db'}`,
      borderRadius: '6px',
      backgroundColor: modoEscuro ? '#2d3032' : '#ffffff',
      color: modoEscuro ? '#e8e6e3' : '#2d3748',
      fontSize: '0.95rem',
      boxSizing: 'border-box',
      fontWeight: 400,
    },
    botao: {
      padding: '10px 16px',
      border: 'none',
      borderRadius: '6px',
      cursor: 'pointer',
      fontSize: '0.95rem',
      fontWeight: 500,
      whiteSpace: 'nowrap',
    },
    botaoPrimario: { backgroundColor: '#3b82f6', color: 'white' },
    botaoSucesso: { backgroundColor: '#22c55e', color: 'white' },
    botaoPerigo: { backgroundColor: '#ef4444', color: 'white' },
    botaoSecundario: {
      backgroundColor: modoEscuro ? '#3a3e42' : '#e2e8f0',
      color: modoEscuro ? '#f8f9fa' : '#2d3748',
    },
    link: {
      background: 'none',
      border: 'none',
      padding: 0,
      color: modoEscuro ? '#93c5fd' : '#2563eb',
      cursor: 'pointer',
      textDecoration: 'underline',
      fontSize: '0.95rem',
    },
    tabelaContainer: {
      overflowX: 'auto',
      width: '100%',
      borderRadius: '6px',
      border: `1px solid ${borda}`,
    },
    tabela: { width: '100%', borderCollapse: 'collapse', minWidth: '500px' },
    celula: { border: `1px solid ${borda}`, padding: '10px 12px', textAlign: 'left' },
    cabecalhoTabela: { backgroundColor: modoEscuro ? '#2d3032' : '#f9fafb', fontWeight: 600 },
    itemLista: {
      display: 'flex',
      justifyContent: 'space-between',
      alignItems: 'center',
      padding: '10px 0',
      borderBottom: `1px solid ${borda}`,
      flexWrap: 'wrap',
      gap: '8px',
    },
    mensagemCarregando: {
      padding: '10px',
      backgroundColor: modoEscuro ? '#3a3426' : '#fffbeb',
      border: `1px solid ${modoEscuro ? '#5a4f36' : '#fde68a'}`,
      borderRadius: '6px',
      marginBottom: '18px',
      textAlign: 'center',
    },
    alertaErro: {
      padding: '10px 12px',
      backgroundColor: modoEscuro ? '#3b1f1f' : '#fef2f2',
      border: `1px solid ${modoEscuro ? '#7f1d1d' : '#fecaca'}`,
      color: modoEscuro ? '#fecaca' : '#b91c1c',
      borderRadius: '6px',
      fontSize: '0.95rem',
    },
    alertaSucesso: {
      padding: '10px 12px',
      backgroundColor: modoEscuro ? '#1d3326' : '#f0fdf4',
      border: `1px solid ${modoEscuro ? '#166534' : '#bbf7d0'}`,
      color: modoEscuro ? '#bbf7d0' : '#166534',
      borderRadius: '6px',
      fontSize: '0.95rem',
    },
    divisor: {
      display: 'flex',
      alignItems: 'center',
      gap: '10px',
      margin: '16px 0',
      color: modoEscuro ? '#9ca3af' : '#6b7280',
      fontSize: '0.85rem',
    },
    textoSuave: { color: modoEscuro ? '#9ca3af' : '#6b7280', fontSize: '0.9rem' },
  });
}

export type Estilos = ReturnType<typeof criarEstilos>;
