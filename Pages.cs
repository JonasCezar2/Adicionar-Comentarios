using System.Net;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;

namespace FishImpress;

public static partial class Pages
{
    public static readonly string[] Categories = ["Action figures", "Decoração", "Cosplay", "Componentes de PC", "Miniaturas", "Utilidades"];
    public static readonly string[] Styles = ["Orgânico", "Minimalista", "Geek", "Futurista", "Técnico", "Artístico"];
    public static readonly string[] Processes = ["FDM", "Resina", "SLS", "Outro"];

    static string E(string? value) => WebUtility.HtmlEncode(value ?? "");
    static string Token(HttpContext ctx, IAntiforgery af) => $"<input type='hidden' name='__RequestVerificationToken' value='{E(af.GetAndStoreTokens(ctx).RequestToken)}'>";
    static string Url(string? value) => Uri.EscapeDataString(value ?? "");
    static string Error(string? value) => value is null ? "" : $"<div class='notice' role='alert'>{E(value)}</div>";
    static string Options(string[] options, string? selected, string first = "Todos") =>
        $"<option value=''>{E(first)}</option>" + string.Join("", options.Select(x => $"<option value='{E(x)}' {(x == selected ? "selected" : "")}>{E(x)}</option>"));

    static string Layout(HttpContext ctx, IAntiforgery af, string title, string content, string searchQuery = "")
    {
        var signed = ctx.User.Identity?.IsAuthenticated == true;
        var nav = signed
            ? $"<a class='nav-link' href='/vendas'>Carteira</a><a class='nav-link' href='/compras'>Compras</a><a class='nav-link' href='/mensagens'>Mensagens</a><a class='nav-link' href='/perfil'>Meu perfil</a><a class='button small' href='/publicar'>+ Publicar projeto</a><form method='post' action='/sair'>{Token(ctx, af)}<button class='nav-link text-button'>Sair</button></form>"
            : "<a class='nav-link' href='/planos'>Publicação e vendas</a><a class='nav-link' href='/entrar'>Entrar</a><a class='button small' href='/cadastrar'>Criar conta</a>";
        return $"""
            <!doctype html><html lang='pt-BR'><head><meta charset='utf-8'><meta name='viewport' content='width=device-width,initial-scale=1'>
            <meta name='theme-color' content='#150a35'><meta name='description' content='Fish Impress: portfólios e projetos de impressão 3D.'>
            <title>{E(title)} · Fish Impress</title><link rel='icon' href='/fish-logo.png'><link rel='stylesheet' href='/site.css'></head>
            <body><header class='site-header'><div class='wrap header-inner'><a class='brand' href='/' aria-label='Fish Impress, início'><span class='fish-mark'><img src='/fish-logo.png' alt=''></span><span>fish<span class='brand-light'>impress</span></span></a>
            <form class='site-search' role='search' method='get' action='/pesquisa'><input type='search' name='q' value='{E(searchQuery)}' maxlength='100' required placeholder='Buscar projetos ou criadores' aria-label='Buscar projetos ou criadores'><button type='submit' aria-label='Pesquisar'><span class='search-icon' aria-hidden='true'></span></button></form>
            <nav aria-label='Navegação principal'><a class='nav-link' href='/'>Explorar</a>{nav}</nav></div></header>
            <main>{content}</main><footer class='site-footer'><div class='wrap'><span class='footer-brand'>fish<span>impress</span></span><p>Um espaço para mostrar o que a imaginação consegue imprimir.</p><small>Projeto colaborativo da IdeiaFish · 2026</small></div></footer></body></html>
            """;
    }

    public static string Home(HttpContext ctx, IAntiforgery af, List<Project> projects, string? category, string? style, string? process)
    {
        var cards = projects.Count > 0 ? string.Join("", projects.Select(Card)) :
            "<div class='empty'><div class='empty-icon'>✦</div><h3>Nenhum projeto encontrado</h3><p>Tente outros filtros ou seja a primeira pessoa a publicar.</p><a class='button' href='/publicar'>Publicar projeto</a></div>";
        var html = $"""
            <section class='hero'><div class='hero-glow'></div><div class='wrap hero-inner'><div class='eyebrow'><span class='eyebrow-dot'></span> COMUNIDADE CRIATIVA DE IMPRESSÃO 3D</div>
            <h1>Ideias que saem<br>da tela e <em>ganham forma.</em></h1><p>Descubra projetos, conheça criadores e mostre ao mundo tudo o que você consegue imprimir.</p>
            <div class='hero-actions'><a class='button' href='#explorar'>Explorar projetos <span>↗</span></a><a class='button ghost' href='/publicar'>Compartilhar meu trabalho</a></div>
            <div class='hero-orbit orbit-one'></div><div class='hero-orbit orbit-two'></div><div class='hero-shape'><div class='shape-top'></div><div class='shape-front'></div><div class='shape-side'></div><span>3D</span></div>
            </div></section>
            <section class='scroll-story' data-scroll-story aria-labelledby='scroll-story-title'>
            <div class='scroll-story-stage'><div class='wrap scroll-story-panel'>
            <div class='scroll-story-copy'><div class='section-kicker'>DO CONCEITO À PEÇA</div><h2 id='scroll-story-title'>Toda ideia<br><em>ganha dimensão.</em></h2>
            <p>Uma forma simples pode virar algo extraordinário. Explore o processo, encontre inspiração e mostre o que você criou.</p>
            <div class='scroll-story-steps' aria-label='Etapas da criação'><div class='scroll-story-step is-active' data-story-step><span>01</span><strong>Imagine</strong></div><div class='scroll-story-step' data-story-step><span>02</span><strong>Modele</strong></div><div class='scroll-story-step' data-story-step><span>03</span><strong>Compartilhe</strong></div></div>
            <div class='scroll-story-progress' aria-hidden='true'><span></span></div></div>
            <div class='scroll-story-visual' aria-hidden='true'><div class='model-halo halo-outer'></div><div class='model-halo halo-inner'></div><div class='model-shadow'></div><div class='model-assembly'><div class='model-solid'><div class='model-face face-front'><i></i></div><div class='model-face face-back'><i></i></div><div class='model-face face-right'><i></i></div><div class='model-face face-left'><i></i></div><div class='model-face face-top'><i></i></div><div class='model-face face-bottom'><i></i></div></div><div class='model-orbit orbit-a'></div><div class='model-orbit orbit-b'></div></div><span class='model-caption'>FORMA 001 / ESTUDO GEOMÉTRICO</span></div>
            </div></div></section>
            <section class='explore wrap' id='explorar'><div class='section-head'><div><div class='section-kicker'>INSPIRE-SE</div><h2>Explore a galeria</h2><p>Peças únicas, processos diferentes e novas ideias a cada projeto.</p></div><span class='result-count'>{projects.Count} projeto{(projects.Count == 1 ? "" : "s")}</span></div>
            <form class='filters' method='get' action='/#explorar'>
            <label><span>Categoria</span><select name='categoria'>{Options(Categories, category, "Todas")}</select></label>
            <label><span>Estilo</span><select name='estilo'>{Options(Styles, style, "Todos")}</select></label>
            <label><span>Técnica</span><select name='tecnica'>{Options(Processes, process, "Todas")}</select></label>
            <button class='button filter-button'>Filtrar</button></form>
            <div class='project-grid'>{cards}</div></section>
            <section class='community'><div class='wrap community-inner'><div><div class='section-kicker'>SUA CRIAÇÃO MERECE SER VISTA</div><h2>Seu próximo projeto<br>pode inspirar alguém.</h2><p>Crie seu espaço, conte a história das suas peças e conecte-se com quem ama impressão 3D.</p><a class='button light' href='/cadastrar'>Criar meu portfólio ↗</a></div><div class='community-art'><span>✳</span><span>✦</span><span>◈</span></div></div></section>
            {ProjectDialogs(ctx, af)}
            """;
        return Layout(ctx, af, "Explore projetos 3D", html + "<script src='/scroll-scene.js' defer></script>");
    }

    public static string SearchResults(HttpContext ctx, IAntiforgery af, List<Project> projects, string query,
        string? category, string? style, string? process, int count, int page, int pages)
    {
        string PageUrl(int number) => E(Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString("/pesquisa",
            new Dictionary<string, string?> { ["q"] = query, ["categoria"] = category, ["estilo"] = style,
                ["tecnica"] = process, ["pagina"] = number.ToString() }));
        var cards = projects.Count > 0 ? string.Join("", projects.Select(Card)) : "";
        var countText = count == 1 ? "1 projeto encontrado" : $"{count} projetos encontrados";
        var content = query.Length == 0
            ? "<div class='empty'><h2>O que você procura?</h2><p>Use a busca no topo para encontrar projetos e criadores.</p></div>"
            : count == 0
                ? "<div class='empty'><h2>Nenhum projeto encontrado</h2><p>Tente outro termo ou busque pelo nome do criador.</p></div>"
                : $"<div class='project-grid'>{cards}</div>";
        var pagination = pages > 1 ? $"""
            <nav class='results-pagination' aria-label='Páginas dos resultados'>
            {(page > 1 ? $"<a class='button ghost-dark small' href='{PageUrl(page - 1)}' rel='prev'>← Anterior</a>" : "")}
            <span>Página {page} de {pages}</span>
            {(page < pages ? $"<a class='button ghost-dark small' href='{PageUrl(page + 1)}' rel='next'>Próxima →</a>" : "")}
            </nav>
            """ : "";
        return Layout(ctx, af, "Resultados da pesquisa", $"""
            <section class='wrap results-page'><div class='results-heading'><h1>Resultados da pesquisa</h1>
            {(query.Length > 0 ? $"<p>{countText} para <strong>“{E(query)}”</strong></p>" : "")}</div>
            {content}{pagination}</section>
            {ProjectDialogs(ctx, af)}
            """, query);
    }




static string Card(Project p)
{
    var cover = Demo.ProjectCover(p);

    var visual = p.ImageData is not null
        ? $"<img src='/projeto/{p.Id}/imagem' alt='{E(p.Title)}' loading='lazy'>"
        : cover is null
            ? $"<div class='card-placeholder motif-{p.Id % 4}'><span>{E(p.Category)}</span><b>✳</b></div>"
            : $"<img src='{E(cover)}' alt='{E(p.Title)}' loading='lazy'>";

    return $"""
        <article class='project-card'><a class='card-image' href='/projeto/{p.Id}' data-project-open='{p.Id}'>{visual}<span class='card-arrow'>↗</span></a>
        <div class='card-body'><div class='card-meta'><span class='pill'>{E(p.Category)}</span><span>{E(p.Process)}</span>{(p.PriceCents > 0 ? $"<span class='pill'>{E(MarketplaceListing.Price(p.PriceCents))}</span>" : "")}</div><h3><a href='/projeto/{p.Id}' data-project-open='{p.Id}'>{E(p.Title)}</a></h3>
        <a class='card-author' href='/criador/{Url(p.Creator.Handle)}'><span class='avatar mini'>{E(Initial(p.Creator.Name))}</span><span>{E(p.Creator.Name)}</span>{(Demo.IsDemo(p.Creator) ? "<span class='plan-badge'>Demo</span>" : "")}<span class='author-handle'>@{E(p.Creator.Handle)}</span></a></div></article>
        """;
}



    static string Initial(string name) => name.Length > 0 ? name[..1].ToUpperInvariant() : "F";
    static string ProfileAvatar(Creator c) => c.AvatarMimeType is not null
        ? $"<img class='profile-photo' src='/avatar/{c.Id}' alt='Foto de {E(c.Name)}'>"
        : c.AvatarUrl is not null
            ? $"<img class='profile-photo' src='{E(c.AvatarUrl)}' alt='Foto de {E(c.Name)}'>"
            : $"<span class='avatar profile-avatar'>{E(Initial(c.Name))}</span>";



//alterado
   
public static string ProjectPage(
    HttpContext ctx,
    IAntiforgery af,
    Project p,
    bool checkoutReady,
    bool hasModel,
    List<ProjectComment> comments)
{
    var owner = ctx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value == p.CreatorId.ToString();

    // Verifica se existe um usuário autenticado.
  var loggedIn = int.TryParse(
    ctx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
    out _);

    var cover = Demo.ProjectCover(p);

    var image = p.ImageData is not null
        ? $"<img src='/projeto/{p.Id}/imagem' alt='{E(p.Title)}'>"
        : cover is null
            ? $"<div class='detail-placeholder motif-{p.Id % 4}'><b>✳</b></div>"
            : $"<img src='{E(cover)}' alt='{E(p.Title)}'>";

    var extras = string.Join("", p.Images
        .Where(x => x.Data is not null || !string.IsNullOrWhiteSpace(x.Url))
        .OrderBy(x => x.Position)
        .Select(x =>
        {
            var src = x.Data is not null
                ? $"/projeto-imagem/{x.Id}"
                : x.Url;

            return $"<img src='{E(src)}' alt='Prévia adicional de {E(p.Title)}' loading='lazy'>";
        }));

    // Monta a lista de comentários do projeto.
    var commentsHtml = comments.Count == 0
        ? "<p class='offsite-note'>Este projeto ainda não possui comentários.</p>"
        : string.Join("", comments.Select(comment => $"""
            <article class='project-comment'>
                <div class='creator-byline'>
                    <span class='avatar'>{E(Initial(comment.Creator.Name))}</span>
                    <div>
                        <strong>{E(comment.Creator.Name)}</strong>
                        <small>{comment.CreatedAt.ToLocalTime():dd/MM/yyyy HH:mm}</small>
                    </div>
                </div>
                <p>{E(comment.Content).Replace("\n", "<br>")}</p>
            </article>
            """));

    // Exibe mensagens de retorno após tentar publicar um comentário.
    var commentStatus = ctx.Request.Query["comentario"].ToString() switch
    {
        "enviado" => "<div class='success-note'>Comentário publicado com sucesso!</div>",
        "invalido" => "<div class='error-note'>O comentário deve ter entre 3 e 1000 caracteres.</div>",
        "nao-autorizado" => "<div class='error-note'>Você precisa comprar este projeto ou baixar seu modelo 3D para comentar.</div>",
        _ => ""
    };

    // Exibe o formulário somente para usuários autenticados.
    var commentForm = loggedIn
        ? $"""
            <form method='post' action='/projeto/{p.Id}/comentarios' class='comment-form'>
                {Token(ctx, af)}
                <label for='comentario'>Escreva seu comentário</label>
                <textarea id='comentario' name='comentario' rows='4' minlength='3' maxlength='1000' required placeholder='Compartilhe sua opinião sobre este projeto...'></textarea>
                <button class='button' type='submit'>Publicar comentário</button>
               
             <p class='offsite-note'>
    {(p.PriceCents == 0
        ? "Para comentar, primeiro baixe o modelo 3D deste projeto."
        : "Para comentar, primeiro realize a compra e aguarde a aprovação do pagamento.")}
</p>

            """
        : "<p class='offsite-note'><a href='/entrar'>Entre na sua conta</a> para publicar um comentário.</p>";

    // Botão para o proprietário retirar o projeto da galeria.
    var delete = owner
        ? $"<form method='post' action='/projeto/{p.Id}/excluir' onsubmit=\"return confirm('Retirar este projeto da galeria?')\">{Token(ctx, af)}<button class='danger-button'>Retirar da galeria</button></form>"
        : "";

    var html = $"""
        <div class='wrap detail-page'>
            <a class='back-link' href='/#explorar'>← Voltar à galeria</a>

            <div class='detail-grid'>
                <div>


<div class='detail-image'>{image}</div>

{(hasModel ? $"""
    <div class='model-actions'>
        <button class='button ghost-dark model-trigger'
                type='button'
                data-model-open='{p.Id}'
                data-model-title='{E(p.Title)}'>
            Ver em 3D
        </button>

        <a class='button'
           href='/projeto/{p.Id}/modelo-3d'
           download>
            Baixar modelo 3D
        </a>
    </div>
    """ : "")}






                <div class='detail-info'>
                    <div class='section-kicker'>PROJETO EM DESTAQUE</div>
                    <h1>{E(p.Title)}</h1>
                    <p class='detail-desc'>{E(p.Description).Replace("\n", "<br>")}</p>

                    <div class='detail-tags'>
                        <span>{E(p.Category)}</span>
                        <span>{E(p.Style)}</span>
                        <span>{E(p.Process)}</span>
                        {(string.IsNullOrEmpty(p.Material) ? "" : $"<span>{E(p.Material)}</span>")}
                    </div>

                    <div class='creator-byline'>
                        <span class='avatar'>{E(Initial(p.Creator.Name))}</span>
                        <div>
                            <small>CRIADO POR</small>
                            <a href='/criador/{Url(p.Creator.Handle)}'>{E(p.Creator.Name)} ↗</a>
                            <span>@{E(p.Creator.Handle)}</span>
                        </div>
                    </div>

                    {ProjectCommerce(ctx, p, checkoutReady)}
                    {delete}
                </div>
            </div>

            {(extras.Length > 0 ? $"<div class='detail-gallery'>{extras}</div>" : "")}

            {(owner ? ModelEditor(ctx, af, p.Id, hasModel) : "")}

            <section class='project-comments' id='comentarios'>
                <div class='section-kicker'>COMUNIDADE</div>
                <h2>Comentários</h2>
                {commentStatus}
                {commentForm}
                <div class='comments-list'>
                    {commentsHtml}
                </div>
            </section>
        </div>

        {(hasModel ? ModelDialog() : "")}
        <script src='/project-modal.js' defer></script>
        """;

    return Layout(ctx, af, p.Title, html);
}

//alterado




    public static string CreatorPage(HttpContext ctx, IAntiforgery af, Creator c, List<Project> projects)
    {
        var owner = ctx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value == c.Id.ToString();
        var avatar = ProfileAvatar(c);
        var action = owner ? "<a class='button ghost-dark' href='/perfil'>Editar perfil</a>" : "";
        var html = $"""
            <section class='profile-hero'><div class='wrap'><div class='profile-top'>{avatar}<div><div class='section-kicker'>{(Demo.IsDemo(c) ? "PERFIL DE DEMONSTRAÇÃO" : "PORTFÓLIO DE CRIADOR")}</div><h1>{E(c.Name)}</h1><p class='handle'>@{E(c.Handle)}</p></div>{action}</div>
            <p class='profile-bio'>{E(c.Bio.Length == 0 ? "Explorando novas formas de criar em 3D." : c.Bio)}</p><div class='profile-facts'>{(c.Style.Length > 0 ? $"<span>✳ {E(c.Style)}</span>" : "")}{(c.Location.Length > 0 ? $"<span>⌖ {E(c.Location)}</span>" : "")}<span>◈ {projects.Count} projetos</span></div></div></section>
            <section class='wrap profile-projects'><div class='section-head'><div><div class='section-kicker'>GALERIA PESSOAL</div><h2>Projetos de {E(c.Name)}</h2></div>{(owner ? "<a class='button small' href='/publicar'>+ Novo projeto</a>" : "")}</div>
            <div class='project-grid'>{(projects.Count > 0 ? string.Join("", projects.Select(Card)) : "<div class='empty'><h3>A galeria ainda está vazia</h3><p>O primeiro projeto vai aparecer aqui.</p></div>")}</div></section>
            """;
        return Layout(ctx, af, c.Name, html);
    }

    public static string Auth(HttpContext ctx, IAntiforgery af, bool register, string? error = null)
    {
        var title = register ? "Crie seu espaço criativo" : "Bem-vindo de volta";
        var form = register ? $"""
            <form method='post' action='/cadastrar'>{Token(ctx, af)}<label>Seu nome<input name='nome' required minlength='2' maxlength='80' autocomplete='name' placeholder='Como você quer ser chamado?'></label>
            <label>Nome de usuário<input name='usuario' required pattern='[a-zA-Z0-9_-]+' minlength='3' maxlength='30' placeholder='seunome'></label>
            <label>E-mail<input type='email' name='email' required autocomplete='email' placeholder='voce@exemplo.com'></label>
            <label>Senha<input type='password' name='senha' required minlength='8' autocomplete='new-password' placeholder='Mínimo de 8 caracteres'></label>
            <button class='button full'>Criar conta ↗</button></form><p class='form-switch'>Já tem uma conta? <a href='/entrar'>Entrar</a></p>
            """ : $"""
            <form method='post' action='/entrar'>{Token(ctx, af)}<label>E-mail<input type='email' name='email' required autocomplete='email' placeholder='voce@exemplo.com'></label>
            <label>Senha<input type='password' name='senha' required autocomplete='current-password' placeholder='Sua senha'></label><button class='button full'>Entrar ↗</button></form>
            <p class='form-switch'>Ainda não tem uma conta? <a href='/cadastrar'>Criar conta</a></p>
            """;
        return Layout(ctx, af, title, $"<section class='form-page'><div class='form-panel'><div class='section-kicker'>FISH IMPRESS</div><h1>{title}</h1><p>{(register ? "Publique seus projetos e construa seu portfólio de impressão 3D." : "Entre para publicar e cuidar do seu portfólio.")}</p>{Error(error)}{form}</div><div class='form-art'><span>Crie.<br>Imprima.<br><em>Compartilhe.</em></span><div class='art-ring'></div></div></section>");
    }

    public static string EditProfile(HttpContext ctx, IAntiforgery af, Creator c, string? error = null) => Layout(ctx, af, "Editar perfil", $"""
        <section class='wrap editor-page'><a class='back-link' href='/criador/{Url(c.Handle)}'>← Voltar ao portfólio</a><div class='editor-card'><div class='section-kicker'>IDENTIDADE CRIATIVA</div><h1>Seu perfil</h1><p>Conte quem você é e o que gosta de imprimir.</p>{(error is null && ctx.Request.Query["salvo"] == "1" ? "<p class='success-note' role='status'>Perfil salvo.</p>" : "")}{Error(error)}
        <form method='post' action='/perfil' enctype='multipart/form-data'>{Token(ctx, af)}<label>Nome<input name='nome' value='{E(c.Name)}' required minlength='2' maxlength='80'></label>
        <label>Bio<textarea name='bio' maxlength='500' rows='4' placeholder='Sua história como criador'>{E(c.Bio)}</textarea></label>
        <div class='form-row'><label>Seu estilo<input name='estilo' value='{E(c.Style)}' maxlength='60' placeholder='Ex.: futurista e funcional'></label><label>Localização<input name='local' value='{E(c.Location)}' maxlength='80' placeholder='Ex.: São Paulo, SP'></label></div>
        <div class='avatar-upload'><div class='profile-upload-preview'>{ProfileAvatar(c)}</div><label>Foto de perfil <small>Envie PNG, JPG ou WebP de até 2 MB</small><input type='file' name='avatar' accept='image/*' aria-describedby='avatar-feedback'><span id='avatar-feedback' role='status'></span></label></div>
        {(c.AvatarMimeType is not null || c.AvatarUrl is not null ? "<label class='avatar-remove'><input type='checkbox' name='remover_avatar' value='1'> Remover foto atual</label>" : "")}
        <button class='button'>Salvar perfil ↗</button></form></div></section><script src='/avatar-upload.js' defer></script>
        """);

    public static string Publish(HttpContext ctx, IAntiforgery af, string? error = null) => Layout(ctx, af, "Publicar projeto", $"""
    <section class='wrap editor-page'><a class='back-link' href='/'>← Voltar à galeria</a><div class='editor-card'><div class='section-kicker'>MOSTRE SEU TRABALHO</div><h1>Publique seu projeto</h1><p>Publique suas criações gratuitamente. Você pode incluir até 10 imagens por projeto.</p>{Error(error)}
    <form method='post' action='/publicar' enctype='multipart/form-data'>{Token(ctx, af)}
    <label>Título do projeto<input name='titulo' required minlength='3' maxlength='100' placeholder='Ex.: Suporte modular para gabinete'></label>

    <label>Descrição<textarea name='descricao' required minlength='20' maxlength='3000' rows='6' placeholder='Qual foi a ideia? Como você criou e imprimiu a peça?'></textarea></label>

    <label>Imagem principal <small>(PNG ou JPG; até 2 MB)</small><input type='file' name='imagem_arquivo' accept='.png,.jpg,.jpeg,image/png,image/jpeg' required></label>

    <label>Imagens adicionais <small>(até 9 imagens PNG ou JPG; até 2 MB cada)</small><input type='file' name='imagens_extras_arquivos' accept='.png,.jpg,.jpeg,image/png,image/jpeg' multiple></label>

    <div class='form-row'><label>Categoria<select name='categoria' required>{Options(Categories, null, "Selecione")}</select></label><label>Estilo<select name='estilo' required>{Options(Styles, null, "Selecione")}</select></label></div>
    <div class='form-row'><label>Técnica<select name='tecnica' required>{Options(Processes, null, "Selecione")}</select></label><label>Material <small>(opcional)</small><input name='material' maxlength='80' placeholder='Ex.: PLA, PETG, resina'></label></div>
    <div class='form-row'><label>Preço da peça (R$) <small>Deixe em branco para exibir apenas no portfólio.</small><input name='preco' inputmode='decimal' maxlength='10' placeholder='Ex.: 69,90'></label><label>Prazo para postar <small>Dias corridos após o pagamento, de 1 a {MarketplaceListing.MaxProductionDays}.</small><input type='number' name='prazo' min='1' max='{MarketplaceListing.MaxProductionDays}' step='1'></label></div>
    <p class='offsite-note'>Ao vender uma peça, você fabrica sob encomenda, prepara o envio e paga o frete. O comprador paga o preço anunciado. Depois de publicar, você poderá adicionar uma prévia 3D pela página do projeto.</p>
    <button class='button'>Publicar projeto ↗</button></form></div></section>
    """);

    static string ContactDialog(HttpContext ctx, IAntiforgery af) => $"""
        <dialog class='contact-dialog' id='contact-dialog' aria-labelledby='contact-title'><div class='dialog-top'><h2 id='contact-title'>Fale com o artista</h2><button type='button' class='dialog-close' data-dialog-close aria-label='Fechar'>×</button></div>
        <p>Descreva o que você procura. O artista receberá sua mensagem aqui no Fish Impress e responderá pelo e-mail informado.</p>
        <form method='post' id='contact-form'>{Token(ctx, af)}<label>Seu nome<input name='nome' required minlength='2' maxlength='80' autocomplete='name'></label><label>Seu e-mail<input name='email' type='email' required maxlength='200' autocomplete='email'></label><label>Mensagem<textarea name='mensagem' required minlength='20' maxlength='2000' rows='6' placeholder='Conte sobre sua ideia, prazo e requisitos.'></textarea></label><input class='honeypot' name='website' tabindex='-1' autocomplete='off' aria-hidden='true'><button class='button full'>Enviar mensagem</button></form>
        <small>Para encomendar uma peça à venda, use a opção de compra na página do projeto.</small></dialog>
        """;

    static string ProjectDialogs(HttpContext ctx, IAntiforgery af) => $"""
        <dialog class='project-dialog' id='project-dialog' aria-labelledby='project-modal-title'><div class='dialog-top'><span class='section-kicker'>PROJETO EM DESTAQUE</span><button type='button' class='dialog-close' data-dialog-close aria-label='Fechar'>×</button></div><div id='project-modal-content'></div></dialog>
        {ContactDialog(ctx, af)}{ModelDialog()}<script src='/project-modal.js' defer></script>
        """;

    static string ModelDialog() => """
        <dialog class='model-dialog' id='model-dialog' aria-labelledby='model-dialog-title'>
        <div class='dialog-top'><h2 id='model-dialog-title'>Prévia 3D</h2><button type='button' class='dialog-close' data-dialog-close aria-label='Fechar prévia 3D' autofocus>×</button></div>
        <div class='model-stage'><div id='model-preview'></div><p id='model-status' role='status'></p></div>
        <p class='model-help'>Arraste para girar. Use a roda do mouse ou faça uma pinça com dois dedos para aproximar.</p>
        </dialog>
        """;

    static string ModelEditor(HttpContext ctx, IAntiforgery af, int projectId, bool hasModel)
    {
        var status = ctx.Request.Query["modelo"].ToString() switch
        {
            "salvo" => "<p class='success-note' role='status'>Prévia 3D salva.</p>",
            "removido" => "<p class='success-note' role='status'>Prévia 3D removida.</p>",
            "invalido" => Error("Envie um GLB 2.0 válido de até 10 MB, com recursos incorporados e sem compressão Draco, Meshopt ou KTX2."),
            _ => ""
        };
        return $"""
            <section class='editor-card model-editor' id='modelo-3d'><h2>Prévia 3D do projeto</h2>
            <p>Envie uma versão da peça em GLB de até 10 MB. O arquivo da prévia será público.</p>{status}
            <form method='post' action='/projeto/{projectId}/modelo-3d' enctype='multipart/form-data'>{Token(ctx, af)}
            <label>Arquivo GLB<input type='file' name='modelo' accept='.glb,model/gltf-binary' required></label>
            <button class='button small'>{(hasModel ? "Substituir prévia" : "Adicionar prévia")}</button></form>
            {(hasModel ? $"<form method='post' action='/projeto/{projectId}/modelo-3d'>{Token(ctx, af)}<button class='danger-button' name='acao' value='remover'>Remover prévia</button></form>" : "")}</section>
            """;
    }

    public static string Plans(HttpContext ctx, IAntiforgery af, Creator? creator) => Layout(ctx, af, "Publicação e vendas", $"""
        <section class='wrap plans-page'><div class='section-kicker'>FISH IMPRESS</div><h1>Publique suas criações de graça.</h1>
        <p>Crie seu portfólio e adicione projetos gratuitamente.</p>
        {(creator is null ? "<a class='button' href='/cadastrar'>Criar conta</a>" : "<a class='button' href='/publicar'>Publicar projeto</a>")}
        {(creator?.MercadoPagoSubscriptionId is not null ? "<p class='plan-notice'>Você tem uma assinatura do modelo anterior. Gerencie a cobrança na sua conta Mercado Pago.</p>" : "")}
        </section>
        """);

    public static string Inbox(HttpContext ctx, IAntiforgery af, List<ContactMessage> messages) => Layout(ctx, af, "Mensagens", $"""
        <section class='wrap inbox-page'><div class='section-kicker'>CONTATOS RECEBIDOS</div><h1>Mensagens para você</h1><p>Responda diretamente pelo e-mail informado. A negociação acontece fora da plataforma.</p>
        {(messages.Count == 0 ? "<div class='empty'><h3>Nenhuma mensagem ainda</h3><p>Quando alguém entrar em contato por um projeto, você verá a mensagem aqui.</p></div>" : string.Join("", messages.Select(m => $"<article class='inbox-card'><div><h2>{E(m.SenderName)}</h2><time>{m.CreatedAt:dd/MM/yyyy HH:mm} UTC</time></div><p>Sobre <a href='/projeto/{m.ProjectId}'>{E(m.Project.Title)}</a></p><p>{E(m.Body).Replace("\n", "<br>")}</p><a class='button small' href='mailto:{E(m.SenderEmail)}?subject={Url("Re: " + m.Project.Title)}'>Responder por e-mail ↗</a></article>")))}
        </section>
        """);
}
