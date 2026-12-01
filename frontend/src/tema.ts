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

/**
 * Paleta lilás + roxo + dourado, com degradês suaves.
 * Todas as cores do sistema saem daqui (modo claro e escuro).
 */
export function paleta(modoEscuro: boolean) {
  return modoEscuro
    ? {
        fundo: 'linear-gradient(160deg, #1b1226 0%, #251836 55%, #2c2316 100%)',
        superficie: '#241a31',
        superficieSuave: '#2e2140',
        borda: '#3f2d57',
        bordaCampo: '#54406f',
        texto: '#ece4f6',
        textoSuave: '#b3a3c8',
        roxo: '#c4a2ec',
        roxoForte: '#a77bd9',
        dourado: '#e6c36a',
        douradoForte: '#d4a94a',
        degradeTitulo: 'linear-gradient(90deg, #d8bff5 0%, #c4a2ec 45%, #e6c36a 100%)',
        degradePrimario: 'linear-gradient(135deg, #9b6bd3 0%, #7a4bb3 100%)',
        degradeDourado: 'linear-gradient(135deg, #f0d68a 0%, #d4a94a 100%)',
        degradeDestaque: 'linear-gradient(135deg, #3a2656 0%, #2e2140 55%, #3a2f1a 100%)',
        sombra: '0 4px 18px rgba(0, 0, 0, 0.35)',
        receita: '#7fd1a6',
        despesa: '#f08ba0',
      }
    : {
        fundo: 'linear-gradient(160deg, #f7f1fd 0%, #eee2fa 50%, #faf1dc 100%)',
        superficie: '#ffffff',
        superficieSuave: '#f6effd',
        borda: '#e6d8f5',
        bordaCampo: '#d6c2ee',
        texto: '#3a2755',
        textoSuave: '#7d6a96',
        roxo: '#7b4bb7',
        roxoForte: '#5e3592',
        dourado: '#c99a2e',
        douradoForte: '#a87b16',
        degradeTitulo: 'linear-gradient(90deg, #5e3592 0%, #9b6bd3 50%, #c99a2e 100%)',
        degradePrimario: 'linear-gradient(135deg, #9b6bd3 0%, #6e3fa8 100%)',
        degradeDourado: 'linear-gradient(135deg, #f3d98f 0%, #d4a94a 100%)',
        degradeDestaque: 'linear-gradient(135deg, #f1e6fc 0%, #f6efff 50%, #fbf0d6 100%)',
        sombra: '0 4px 18px rgba(110, 63, 168, 0.10)',
        receita: '#2e8b62',
        despesa: '#c94a68',
      };
}

/** Estilos responsivos compartilhados por todas as telas. */
export function criarEstilos(modoEscuro: boolean) {
  const c = paleta(modoEscuro);
  const campoBase: CSSProperties = {
    padding: '10px 12px',
    border: `1px solid ${c.bordaCampo}`,
    borderRadius: '8px',
    backgroundColor: modoEscuro ? '#2b1f3a' : '#fdfbff',
    color: c.texto,
    fontSize: '0.95rem',
    boxSizing: 'border-box',
    fontWeight: 400,
  };
  return definirEstilos({
    /** Fundo da página inteira (aplicado no body pelo App). */
    fundoPagina: {
      backgroundImage: c.fundo,
      color: c.texto,
    },
    container: {
      maxWidth: '1000px',
      width: '100%',
      margin: '0 auto',
      padding: '16px',
      boxSizing: 'border-box',
      fontFamily: "'Segoe UI', Arial, sans-serif",
      color: c.texto,
      minHeight: '100vh',
      transition: 'color 0.3s ease',
    },
    containerEstreito: {
      maxWidth: '460px',
      margin: '0 auto',
      width: '100%',
    },
    /** Tela pública: conteúdo centralizado na vertical e na horizontal. */
    telaCentralizada: {
      position: 'relative',
      minHeight: '100vh',
      display: 'flex',
      flexDirection: 'column',
      alignItems: 'center',
      justifyContent: 'center',
      padding: '72px 16px 32px',
      boxSizing: 'border-box',
      fontFamily: "'Segoe UI', Arial, sans-serif",
      color: c.texto,
    },
    marca: {
      width: 56,
      height: 56,
      margin: '0 auto 10px',
      borderRadius: '50%',
      display: 'flex',
      alignItems: 'center',
      justifyContent: 'center',
      fontSize: '1.6rem',
      backgroundImage: c.degradeDourado,
      boxShadow: c.sombra,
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
      margin: 0,
      fontSize: 'clamp(1.4rem, 4vw, 1.8rem)',
      lineHeight: '1.3',
      fontWeight: 700,
      backgroundImage: c.degradeTitulo,
      WebkitBackgroundClip: 'text',
      backgroundClip: 'text',
      WebkitTextFillColor: 'transparent',
      color: c.roxo,
    },
    subtitulo: { marginTop: 0, marginBottom: '16px', fontSize: '1.1rem', color: c.roxo },
    botaoTema: {
      padding: '8px 14px',
      border: `1px solid ${c.borda}`,
      borderRadius: '999px',
      cursor: 'pointer',
      backgroundColor: c.superficie,
      color: c.texto,
      fontWeight: 500,
      fontSize: '0.95rem',
      whiteSpace: 'nowrap',
      boxShadow: c.sombra,
    },
    cartao: {
      backgroundColor: c.superficie,
      padding: '18px',
      borderRadius: '14px',
      marginBottom: '22px',
      border: `1px solid ${c.borda}`,
      borderTop: `3px solid ${c.dourado}`,
      boxShadow: c.sombra,
      width: '100%',
      boxSizing: 'border-box',
    },
    /** Cartão em destaque (Resumo Geral): degradê lilás → dourado. */
    cartaoDestaque: {
      backgroundImage: c.degradeDestaque,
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
      color: c.texto,
    },
    input: {
      ...campoBase,
      flex: '1 1 180px',
      minWidth: '160px',
    },
    // Campo em formulários verticais (rótulo acima): sem flex-basis, que numa coluna viraria altura
    campo: {
      ...campoBase,
      width: '100%',
    },
    botao: {
      padding: '10px 18px',
      border: 'none',
      borderRadius: '8px',
      cursor: 'pointer',
      fontSize: '0.95rem',
      fontWeight: 600,
      whiteSpace: 'nowrap',
    },
    botaoPrimario: {
      backgroundImage: c.degradePrimario,
      color: 'white',
      boxShadow: '0 2px 8px rgba(110, 63, 168, 0.30)',
    },
    botaoSucesso: {
      backgroundImage: c.degradeDourado,
      color: '#3d2a05',
      boxShadow: '0 2px 8px rgba(201, 154, 46, 0.30)',
    },
    botaoPerigo: { backgroundImage: 'linear-gradient(135deg, #e07a92 0%, #c94a68 100%)', color: 'white' },
    botaoSecundario: {
      backgroundColor: c.superficieSuave,
      color: c.roxo,
      border: `1px solid ${c.borda}`,
    },
    link: {
      background: 'none',
      border: 'none',
      padding: 0,
      color: c.roxo,
      cursor: 'pointer',
      textDecoration: 'underline',
      textDecorationColor: c.dourado,
      fontSize: '0.95rem',
      fontWeight: 500,
    },
    tabelaContainer: {
      overflowX: 'auto',
      width: '100%',
      borderRadius: '10px',
      border: `1px solid ${c.borda}`,
    },
    tabela: { width: '100%', borderCollapse: 'collapse', minWidth: '500px' },
    celula: { borderBottom: `1px solid ${c.borda}`, padding: '10px 12px', textAlign: 'left' },
    cabecalhoTabela: {
      backgroundImage: modoEscuro
        ? 'linear-gradient(90deg, #352548 0%, #3a2f1f 100%)'
        : 'linear-gradient(90deg, #f1e6fc 0%, #fbf3df 100%)',
      color: c.roxo,
      fontWeight: 600,
    },
    itemLista: {
      display: 'flex',
      justifyContent: 'space-between',
      alignItems: 'center',
      padding: '10px 0',
      borderBottom: `1px solid ${c.borda}`,
      flexWrap: 'wrap',
      gap: '8px',
    },
    mensagemCarregando: {
      padding: '10px 14px',
      backgroundImage: modoEscuro
        ? 'linear-gradient(90deg, #3a2f1a 0%, #33244a 100%)'
        : 'linear-gradient(90deg, #fbf0d6 0%, #f3e9fd 100%)',
      border: `1px solid ${modoEscuro ? '#5c4a26' : '#ecd9a8'}`,
      borderRadius: '10px',
      marginBottom: '18px',
      textAlign: 'center',
    },
    alertaErro: {
      padding: '10px 12px',
      backgroundColor: modoEscuro ? '#3b1f2a' : '#fdf0f3',
      border: `1px solid ${modoEscuro ? '#7a2e45' : '#f3c4d0'}`,
      color: modoEscuro ? '#f6c3d0' : '#a8324f',
      borderRadius: '8px',
      fontSize: '0.95rem',
    },
    alertaSucesso: {
      padding: '10px 12px',
      backgroundColor: modoEscuro ? '#2d2640' : '#f6effd',
      border: `1px solid ${modoEscuro ? '#5c4a26' : '#e5cf94'}`,
      color: modoEscuro ? '#e9d9a6' : '#5e3592',
      borderRadius: '8px',
      fontSize: '0.95rem',
    },
    divisor: {
      display: 'flex',
      alignItems: 'center',
      gap: '10px',
      margin: '16px 0',
      color: c.textoSuave,
      fontSize: '0.85rem',
    },
    textoSuave: { color: c.textoSuave, fontSize: '0.9rem' },
    receita: { color: c.receita, fontWeight: 500 },
    despesa: { color: c.despesa, fontWeight: 500 },
  });
}

export type Estilos = ReturnType<typeof criarEstilos>;
