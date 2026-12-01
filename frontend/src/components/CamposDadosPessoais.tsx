import { Estilos } from '../tema';
import { dataMaximaNascimento, mascaraCpf, mascaraRg, mascaraTelefone } from '../utils/validacoes';

export interface DadosPessoais {
  nomeCompleto: string;
  cpf: string;
  rg: string;
  telefone: string;
  dataNascimento: string;
}

export const DADOS_PESSOAIS_VAZIOS: DadosPessoais = {
  nomeCompleto: '', cpf: '', rg: '', telefone: '', dataNascimento: '',
};

interface Props {
  estilos: Estilos;
  dados: DadosPessoais;
  onChange: (dados: DadosPessoais) => void;
  desabilitado?: boolean;
}

/** Nome, CPF, RG, telefone e data de nascimento (comum ao cadastro por e-mail e por Google/Microsoft). */
export default function CamposDadosPessoais({ estilos, dados, onChange, desabilitado }: Props) {
  const campo = (nome: keyof DadosPessoais, valor: string) => onChange({ ...dados, [nome]: valor });
  return (
    <>
      <label style={estilos.rotulo}>
        Nome completo
        <input style={estilos.campo} value={dados.nomeCompleto} autoComplete="name" required
          maxLength={120} disabled={desabilitado}
          onChange={(e) => campo('nomeCompleto', e.target.value)} />
      </label>
      <div style={{ display: 'flex', gap: '12px', flexWrap: 'wrap' }}>
        <label style={{ ...estilos.rotulo, flex: '1 1 160px' }}>
          CPF
          <input style={estilos.campo} value={dados.cpf} inputMode="numeric" placeholder="000.000.000-00"
            required disabled={desabilitado}
            onChange={(e) => campo('cpf', mascaraCpf(e.target.value))} />
        </label>
        <label style={{ ...estilos.rotulo, flex: '1 1 160px' }}>
          RG
          <input style={estilos.campo} value={dados.rg} placeholder="00.000.000-0" required disabled={desabilitado}
            onChange={(e) => campo('rg', mascaraRg(e.target.value))} />
        </label>
      </div>
      <div style={{ display: 'flex', gap: '12px', flexWrap: 'wrap' }}>
        <label style={{ ...estilos.rotulo, flex: '1 1 160px' }}>
          Telefone
          <input style={estilos.campo} value={dados.telefone} inputMode="tel" autoComplete="tel-national"
            placeholder="(11) 91234-5678" required disabled={desabilitado}
            onChange={(e) => campo('telefone', mascaraTelefone(e.target.value))} />
        </label>
        <label style={{ ...estilos.rotulo, flex: '1 1 160px' }}>
          Data de nascimento
          <input style={estilos.campo} type="date" value={dados.dataNascimento} autoComplete="bday"
            max={dataMaximaNascimento()} required disabled={desabilitado}
            onChange={(e) => campo('dataNascimento', e.target.value)} />
        </label>
      </div>
      <p style={{ ...estilos.textoSuave, margin: 0 }}>É necessário ter 18 anos ou mais para criar uma conta.</p>
    </>
  );
}
