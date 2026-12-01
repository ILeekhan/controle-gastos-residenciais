import { ChangeEvent, FormEvent, useState } from 'react';
import QRCode from 'qrcode';
import api from '../api';
import { urlFoto, useAuth } from '../auth/AuthContext';
import { Usuario } from '../auth/tipos';
import Avatar from '../components/Avatar';
import { Estilos } from '../tema';
import { mensagemDeErro } from '../utils/erros';
import { prepararFoto } from '../utils/imagem';
import { mascaraTelefone, somenteDigitos, telefoneValido, validarSenha } from '../utils/validacoes';

interface Props {
  estilos: Estilos;
}

type Aviso = { tipo: 'erro' | 'sucesso'; texto: string } | null;

function AvisoSecao({ aviso, estilos }: { aviso: Aviso; estilos: Estilos }) {
  if (!aviso) return null;
  return (
    <div role={aviso.tipo === 'erro' ? 'alert' : 'status'}
      style={aviso.tipo === 'erro' ? estilos.alertaErro : estilos.alertaSucesso}>
      {aviso.texto}
    </div>
  );
}

const formatarData = (iso: string) => iso.split('-').reverse().join('/');

export default function Perfil({ estilos }: Props) {
  const { usuario, atualizarUsuario, sair, sairDeTodos } = useAuth();
  const u = usuario as Usuario;

  // ---- Foto
  const [avisoFoto, setAvisoFoto] = useState<Aviso>(null);
  const [enviandoFoto, setEnviandoFoto] = useState(false);

  const enviarFoto = async (e: ChangeEvent<HTMLInputElement>) => {
    const arquivo = e.target.files?.[0];
    e.target.value = '';
    if (!arquivo) return;
    setEnviandoFoto(true);
    setAvisoFoto(null);
    try {
      let limpa: File;
      try {
        limpa = await prepararFoto(arquivo); // remove EXIF/GPS antes de enviar
      } catch (e: any) {
        setAvisoFoto({ tipo: 'erro', texto: e.message });
        return;
      }
      const form = new FormData();
      form.append('foto', limpa);
      const r = await api.post<Usuario>('/Usuarios/me/foto', form);
      atualizarUsuario(r.data);
      setAvisoFoto({ tipo: 'sucesso', texto: 'Foto atualizada.' });
    } catch (err) {
      setAvisoFoto({ tipo: 'erro', texto: mensagemDeErro(err, 'Erro ao enviar a foto.') });
    } finally {
      setEnviandoFoto(false);
    }
  };

  const removerFoto = async () => {
    setEnviandoFoto(true);
    try {
      const r = await api.delete<Usuario>('/Usuarios/me/foto');
      atualizarUsuario(r.data);
      setAvisoFoto({ tipo: 'sucesso', texto: 'Foto removida.' });
    } catch (err) {
      setAvisoFoto({ tipo: 'erro', texto: mensagemDeErro(err, 'Erro ao remover a foto.') });
    } finally {
      setEnviandoFoto(false);
    }
  };

  // ---- Dados pessoais
  const [dados, setDados] = useState({
    nomeCompleto: u.nomeCompleto,
    telefone: mascaraTelefone(u.telefone),
  });
  const [avisoDados, setAvisoDados] = useState<Aviso>(null);

  const salvarDados = async (e: FormEvent) => {
    e.preventDefault();
    if (!telefoneValido(dados.telefone)) {
      setAvisoDados({ tipo: 'erro', texto: 'Telefone inválido. Informe DDD + número.' });
      return;
    }
    try {
      const r = await api.put<Usuario>('/Usuarios/me', {
        nomeCompleto: dados.nomeCompleto.trim(),
        telefone: somenteDigitos(dados.telefone),
      });
      atualizarUsuario(r.data);
      setAvisoDados({ tipo: 'sucesso', texto: 'Dados atualizados.' });
    } catch (err) {
      setAvisoDados({ tipo: 'erro', texto: mensagemDeErro(err, 'Erro ao salvar os dados.') });
    }
  };

  // ---- Senha
  const [senhas, setSenhas] = useState({ atual: '', nova: '', confirmacao: '' });
  const [avisoSenha, setAvisoSenha] = useState<Aviso>(null);

  const alterarSenha = async (e: FormEvent) => {
    e.preventDefault();
    const problema = validarSenha(senhas.nova)
      ?? (senhas.nova !== senhas.confirmacao ? 'A confirmação de senha não confere.' : null);
    if (problema) {
      setAvisoSenha({ tipo: 'erro', texto: problema });
      return;
    }
    try {
      await api.put('/Usuarios/me/senha', {
        senhaAtual: senhas.atual,
        novaSenha: senhas.nova,
        confirmacaoSenha: senhas.confirmacao,
      });
      setSenhas({ atual: '', nova: '', confirmacao: '' });
      if (!u.possuiSenha) atualizarUsuario({ ...u, possuiSenha: true });
      setAvisoSenha({ tipo: 'sucesso', texto: u.possuiSenha ? 'Senha alterada.' : 'Senha definida. Agora você também pode entrar com e-mail e senha.' });
    } catch (err) {
      setAvisoSenha({ tipo: 'erro', texto: mensagemDeErro(err, 'Erro ao alterar a senha.') });
    }
  };

  // ---- Verificação em duas etapas
  const [configuracao, setConfiguracao] = useState<{ segredo: string; qr: string } | null>(null);
  const [codigo2fa, setCodigo2fa] = useState('');
  const [codigosRecuperacao, setCodigosRecuperacao] = useState<string[] | null>(null);
  const [aviso2fa, setAviso2fa] = useState<Aviso>(null);

  const iniciar2fa = async () => {
    setAviso2fa(null);
    try {
      const r = await api.post<{ segredo: string; otpAuthUri: string }>('/Auth/2fa/configurar');
      const qr = await QRCode.toDataURL(r.data.otpAuthUri, { width: 220, margin: 1 });
      setConfiguracao({ segredo: r.data.segredo, qr });
      setCodigo2fa('');
    } catch (err) {
      setAviso2fa({ tipo: 'erro', texto: mensagemDeErro(err, 'Erro ao iniciar a configuração.') });
    }
  };

  const ativar2fa = async (e: FormEvent) => {
    e.preventDefault();
    try {
      const r = await api.post<{ codigosRecuperacao: string[] }>('/Auth/2fa/ativar', { codigo: codigo2fa });
      setCodigosRecuperacao(r.data.codigosRecuperacao);
      setConfiguracao(null);
      setCodigo2fa('');
      atualizarUsuario({ ...u, doisFatoresAtivo: true });
      setAviso2fa({ tipo: 'sucesso', texto: 'Verificação em duas etapas ativada!' });
    } catch (err) {
      setAviso2fa({ tipo: 'erro', texto: mensagemDeErro(err, 'Código inválido.') });
    }
  };

  const desativar2fa = async (e: FormEvent) => {
    e.preventDefault();
    if (!window.confirm('Desativar a verificação em duas etapas deixa sua conta menos protegida. Continuar?')) return;
    try {
      await api.post('/Auth/2fa/desativar', { codigo: codigo2fa });
      setCodigo2fa('');
      setCodigosRecuperacao(null);
      atualizarUsuario({ ...u, doisFatoresAtivo: false });
      setAviso2fa({ tipo: 'sucesso', texto: 'Verificação em duas etapas desativada.' });
    } catch (err) {
      setAviso2fa({ tipo: 'erro', texto: mensagemDeErro(err, 'Código inválido.') });
    }
  };

  // ---- Excluir conta
  const excluirConta = async () => {
    if (!window.confirm('Excluir sua conta apaga definitivamente todas as pessoas e transações cadastradas. Continuar?')) return;
    try {
      await api.delete('/Usuarios/me');
      sair();
    } catch (err) {
      alert(mensagemDeErro(err, 'Erro ao excluir a conta.'));
    }
  };

  const vinculos = [u.vinculadoGoogle && 'Google', u.vinculadoMicrosoft && 'Microsoft'].filter(Boolean).join(' e ');

  return (
    <>
      {/* Foto de perfil */}
      <div style={estilos.cartao}>
        <h3 style={estilos.subtitulo}>Foto de perfil</h3>
        <div style={{ display: 'flex', alignItems: 'center', gap: '16px', flexWrap: 'wrap' }}>
          <Avatar nome={u.nomeCompleto} url={urlFoto(u)} tamanho={88} />
          <div style={{ display: 'flex', gap: '10px', flexWrap: 'wrap' }}>
            <label style={{ ...estilos.botao, ...estilos.botaoPrimario, opacity: enviandoFoto ? 0.6 : 1 }}>
              {u.fotoUrl ? 'Trocar foto' : 'Enviar foto'}
              <input type="file" accept="image/jpeg,image/png,image/webp" hidden onChange={enviarFoto}
                disabled={enviandoFoto} />
            </label>
            {u.fotoUrl && (
              <button style={{ ...estilos.botao, ...estilos.botaoSecundario }} onClick={removerFoto} disabled={enviandoFoto}>
                Remover
              </button>
            )}
          </div>
        </div>
        <p style={estilos.textoSuave}>JPG, PNG ou WEBP com até 2 MB.</p>
        <AvisoSecao aviso={avisoFoto} estilos={estilos} />
      </div>

      {/* Dados pessoais */}
      <div style={estilos.cartao}>
        <h3 style={estilos.subtitulo}>Dados pessoais</h3>
        <form onSubmit={salvarDados} style={estilos.formularioVertical}>
          <label style={estilos.rotulo}>
            Nome completo
            <input style={estilos.campo} value={dados.nomeCompleto} required maxLength={120}
              onChange={(e) => setDados({ ...dados, nomeCompleto: e.target.value })} />
          </label>
          <label style={estilos.rotulo}>
            Telefone
            <input style={estilos.campo} value={dados.telefone} inputMode="tel" required
              onChange={(e) => setDados({ ...dados, telefone: mascaraTelefone(e.target.value) })} />
          </label>
          <div style={{ display: 'flex', gap: '12px', flexWrap: 'wrap' }}>
            <label style={{ ...estilos.rotulo, flex: '1 1 160px' }}>
              CPF
              <input style={estilos.campo} value={u.cpf} disabled />
            </label>
            <label style={{ ...estilos.rotulo, flex: '1 1 160px' }}>
              RG
              <input style={estilos.campo} value={u.rg} disabled />
            </label>
            <label style={{ ...estilos.rotulo, flex: '1 1 160px' }}>
              Data de nascimento
              <input style={estilos.campo} value={formatarData(u.dataNascimento)} disabled />
            </label>
          </div>
          <label style={estilos.rotulo}>
            E-mail
            <input style={estilos.campo} value={u.email} disabled />
          </label>
          <p style={{ ...estilos.textoSuave, margin: 0 }}>
            🔒 CPF e RG são exibidos parcialmente e guardados criptografados.
            {vinculos && ` Conta vinculada ao ${vinculos}.`}
          </p>
          <AvisoSecao aviso={avisoDados} estilos={estilos} />
          <button type="submit" style={{ ...estilos.botao, ...estilos.botaoSucesso, alignSelf: 'flex-start' }}>
            Salvar
          </button>
        </form>
      </div>

      {/* Verificação em duas etapas */}
      <div style={estilos.cartao}>
        <h3 style={estilos.subtitulo}>
          Verificação em duas etapas {u.doisFatoresAtivo ? '✅ Ativa' : '⚠️ Desativada'}
        </h3>
        <AvisoSecao aviso={aviso2fa} estilos={estilos} />

        {codigosRecuperacao && (
          <div style={{ ...estilos.alertaSucesso, marginTop: '12px' }}>
            <strong>Guarde estes códigos de recuperação em local seguro.</strong> Cada um pode ser usado uma única
            vez para entrar caso você perca o celular. Eles não serão exibidos novamente.
            <pre style={{ fontSize: '1rem', columns: 2, margin: '10px 0 0' }}>{codigosRecuperacao.join('\n')}</pre>
          </div>
        )}

        {!u.doisFatoresAtivo && !configuracao && (
          <>
            <p>Além da senha, será pedido um código do aplicativo autenticador do seu celular a cada login.</p>
            <button style={{ ...estilos.botao, ...estilos.botaoPrimario }} onClick={iniciar2fa}>
              Ativar verificação em duas etapas
            </button>
          </>
        )}

        {!u.doisFatoresAtivo && configuracao && (
          <form onSubmit={ativar2fa} style={estilos.formularioVertical}>
            <p style={{ marginBottom: 0 }}>
              1. Escaneie o QR Code com o Google Authenticator, Microsoft Authenticator ou Authy.
            </p>
            <img src={configuracao.qr} alt="QR Code para o aplicativo autenticador"
              style={{ width: 220, height: 220, alignSelf: 'center', background: 'white', padding: 8, borderRadius: 8 }} />
            <p style={{ ...estilos.textoSuave, margin: 0, wordBreak: 'break-all' }}>
              Não consegue escanear? Digite a chave: <code>{configuracao.segredo}</code>
            </p>
            <label style={estilos.rotulo}>
              2. Digite o código de 6 dígitos exibido no aplicativo
              <input style={{ ...estilos.campo, letterSpacing: '6px', fontSize: '1.2rem' }} value={codigo2fa}
                inputMode="numeric" autoComplete="one-time-code" placeholder="000000" required
                onChange={(e) => setCodigo2fa(e.target.value.replace(/\D/g, '').slice(0, 6))} />
            </label>
            <div style={{ display: 'flex', gap: '10px' }}>
              <button type="submit" style={{ ...estilos.botao, ...estilos.botaoSucesso }}>Confirmar e ativar</button>
              <button type="button" style={{ ...estilos.botao, ...estilos.botaoSecundario }}
                onClick={() => setConfiguracao(null)}>Cancelar</button>
            </div>
          </form>
        )}

        {u.doisFatoresAtivo && (
          <form onSubmit={desativar2fa} style={{ ...estilos.formulario, marginTop: '12px' }}>
            <input style={estilos.input} value={codigo2fa} placeholder="Código do app ou de recuperação" required
              onChange={(e) => setCodigo2fa(e.target.value.toUpperCase().slice(0, 11))} aria-label="Código para desativar" />
            <button type="submit" style={{ ...estilos.botao, ...estilos.botaoPerigo }}>Desativar</button>
          </form>
        )}
      </div>

      {/* Senha */}
      <div style={estilos.cartao}>
        <h3 style={estilos.subtitulo}>{u.possuiSenha ? 'Alterar senha' : 'Definir senha'}</h3>
        {!u.possuiSenha && (
          <p style={{ marginTop: 0 }}>Sua conta foi criada com Google/Microsoft. Defina uma senha para entrar também com e-mail.</p>
        )}
        <form onSubmit={alterarSenha} style={estilos.formularioVertical}>
          {u.possuiSenha && (
            <label style={estilos.rotulo}>
              Senha atual
              <input style={estilos.campo} type="password" value={senhas.atual} required autoComplete="current-password"
                onChange={(e) => setSenhas({ ...senhas, atual: e.target.value })} />
            </label>
          )}
          <label style={estilos.rotulo}>
            Nova senha
            <input style={estilos.campo} type="password" value={senhas.nova} required autoComplete="new-password"
              onChange={(e) => setSenhas({ ...senhas, nova: e.target.value })} />
          </label>
          <label style={estilos.rotulo}>
            Confirmar nova senha
            <input style={estilos.campo} type="password" value={senhas.confirmacao} required autoComplete="new-password"
              onChange={(e) => setSenhas({ ...senhas, confirmacao: e.target.value })} />
          </label>
          <AvisoSecao aviso={avisoSenha} estilos={estilos} />
          <button type="submit" style={{ ...estilos.botao, ...estilos.botaoPrimario, alignSelf: 'flex-start' }}>
            Salvar senha
          </button>
        </form>
      </div>

      {/* Sessões */}
      <div style={estilos.cartao}>
        <h3 style={estilos.subtitulo}>Sessões</h3>
        <p style={{ marginTop: 0 }}>
          Perdeu o celular ou entrou em um computador compartilhado? Encerre o acesso em todos os dispositivos.
        </p>
        <button style={{ ...estilos.botao, ...estilos.botaoSecundario }}
          onClick={async () => {
            if (!window.confirm('Encerrar a sessão em todos os dispositivos, inclusive neste?')) return;
            try {
              await sairDeTodos();
            } catch (err) {
              alert(mensagemDeErro(err, 'Erro ao encerrar as sessões.'));
            }
          }}>
          Sair de todos os dispositivos
        </button>
      </div>

      {/* Zona de perigo */}
      <div style={estilos.cartao}>
        <h3 style={estilos.subtitulo}>Excluir conta</h3>
        <p style={{ marginTop: 0 }}>Remove definitivamente sua conta, pessoas, transações e foto.</p>
        <button style={{ ...estilos.botao, ...estilos.botaoPerigo }} onClick={excluirConta}>Excluir minha conta</button>
      </div>
    </>
  );
}
