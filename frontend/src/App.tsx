import { useEffect, useState } from 'react';
import { AuthProvider, urlFoto, useAuth } from './auth/AuthContext';
import Avatar from './components/Avatar';
import Admin from './pages/Admin';
import Cadastro from './pages/Cadastro';
import CompletarCadastroSocial from './pages/CompletarCadastroSocial';
import Login from './pages/Login';
import Painel from './pages/Painel';
import Perfil from './pages/Perfil';
import VerificarDoisFatores from './pages/VerificarDoisFatores';
import { criarEstilos, useModoEscuro } from './tema';

type TelaPublica = 'login' | 'cadastro';
type TelaLogada = 'painel' | 'perfil' | 'admin';

function Conteudo() {
  const { usuario, carregandoSessao, doisFatoresPendente, cadastroSocialPendente, sair } = useAuth();
  const [modoEscuro, setModoEscuro] = useModoEscuro();
  const [telaPublica, setTelaPublica] = useState<TelaPublica>('login');
  const [telaLogada, setTelaLogada] = useState<TelaLogada>('painel');
  const estilos = criarEstilos(modoEscuro);

  // Ao entrar ou sair, reinicia a navegação (login -> painel; sair -> tela de login)
  const logado = !!usuario;
  useEffect(() => {
    setTelaLogada('painel');
    setTelaPublica('login');
  }, [logado]);

  // O degradê lilás/dourado cobre a página inteira, não só a coluna central
  useEffect(() => {
    document.body.style.backgroundImage = estilos.fundoPagina.backgroundImage as string;
    document.body.style.color = estilos.fundoPagina.color as string;
    document.documentElement.style.backgroundColor = modoEscuro ? '#1b1226' : '#f7f1fd';
  }, [estilos.fundoPagina.backgroundImage, estilos.fundoPagina.color, modoEscuro]);

  if (carregandoSessao) {
    return <div style={estilos.container}><p>Carregando...</p></div>;
  }

  const props = { estilos, modoEscuro, setModoEscuro };

  if (!usuario) {
    if (doisFatoresPendente) return <VerificarDoisFatores {...props} />;
    if (cadastroSocialPendente) return <CompletarCadastroSocial {...props} />;
    return telaPublica === 'login'
      ? <Login {...props} irParaCadastro={() => setTelaPublica('cadastro')} />
      : <Cadastro {...props} irParaLogin={() => setTelaPublica('login')} />;
  }

  return (
    <div style={estilos.container}>
      <div style={estilos.cabecalho}>
        <h1 style={estilos.titulo}>Controle de Gastos Residenciais</h1>
        <div style={{ display: 'flex', alignItems: 'center', gap: '10px', flexWrap: 'wrap' }}>
          {telaLogada !== 'painel' && (
            <button style={estilos.botaoTema} onClick={() => setTelaLogada('painel')}>← Painel</button>
          )}
          {usuario.administrador && telaLogada !== 'admin' && (
            <button style={estilos.botaoTema} onClick={() => setTelaLogada('admin')}>🛡️ Administração</button>
          )}
          <button
            onClick={() => setTelaLogada('perfil')}
            style={{ ...estilos.botaoTema, display: 'flex', alignItems: 'center', gap: '8px', padding: '4px 12px 4px 4px' }}
            title="Meu perfil"
          >
            <Avatar nome={usuario.nomeCompleto} url={urlFoto(usuario)} tamanho={30} />
            {usuario.nomeCompleto.split(' ')[0]}
          </button>
          <button style={estilos.botaoTema} onClick={() => setModoEscuro(!modoEscuro)}>
            {modoEscuro ? '☀️ Modo Claro' : '🌙 Modo Escuro'}
          </button>
          <button style={estilos.botaoTema} onClick={sair}>Sair</button>
        </div>
      </div>

      {!usuario.doisFatoresAtivo && telaLogada === 'painel' && (
        <div style={{ ...estilos.mensagemCarregando, textAlign: 'left' }}>
          🔒 Proteja sua conta: ative a verificação em duas etapas no{' '}
          <button style={estilos.link} onClick={() => setTelaLogada('perfil')}>seu perfil</button>.
        </div>
      )}

      {telaLogada === 'painel' && <Painel estilos={estilos} modoEscuro={modoEscuro} />}
      {telaLogada === 'perfil' && <Perfil estilos={estilos} />}
      {telaLogada === 'admin' && <Admin estilos={estilos} irParaPerfil={() => setTelaLogada('perfil')} />}
    </div>
  );
}

function App() {
  return (
    <AuthProvider>
      <Conteudo />
    </AuthProvider>
  );
}

export default App;
