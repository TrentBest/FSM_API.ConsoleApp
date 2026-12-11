(() => {
  const cinematic = document.getElementById('cinematic');
  const cinematicKicker = document.getElementById('cinematic-kicker');
  const cinematicTitle = document.getElementById('cinematic-title');
  const cinematicCopy = document.getElementById('cinematic-copy');
  const cinematicProgress = document.getElementById('cinematic-progress');
  const progressTrack = cinematic.querySelector('[role="progressbar"]');
  const skipOpening = document.getElementById('cinematic-skip');
  const pauseOpening = document.getElementById('cinematic-pause');
  const replayOpening = document.getElementById('replay-opening');
  const mainContent = document.getElementById('flight-deck');
  const pageFooter = document.querySelector('footer');
  const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');
  const openingBeats = [
    { kicker:'01 / ARRIVAL', title:'A place for<br><em>the work to happen.</em>', copy:'A dependable console host gives every executor a place to begin, operate, and finish cleanly.' },
    { kicker:'02 / PURPOSE', title:'The host owns<br><em>the session.</em>', copy:'Streams, prompts, command dispatch, and orderly disposal belong to the host—not to every domain implementation.' },
    { kicker:'03 / COMPOSITION', title:'Choose the<br><em>executor.</em>', copy:'A registered executor brings its own commands and domain behavior. The host stays useful, stable, and replaceable.' },
    { kicker:'04 / PROOF', title:'A real state<br><em>machine underneath.</em>', copy:'The operator-light example uses the published FSM_API 1.0.13 contract: Off, On, transition, enter, and release.' },
    { kicker:'05 / HANDOFF', title:'Your station<br><em>is ready.</em>', copy:'Explore the catalog, run the browser teaching model, inspect the source, and build an executor of your own.' }
  ];
  let openingIndex = 0;
  let openingTimer = null;
  let openingPaused = false;

  function renderOpeningBeat() {
    const beat = openingBeats[openingIndex];
    cinematicKicker.textContent = beat.kicker;
    cinematicTitle.innerHTML = beat.title;
    cinematicCopy.textContent = beat.copy;
    cinematicProgress.style.width = ((openingIndex + 1) / openingBeats.length * 100) + '%';
    progressTrack.setAttribute('aria-valuenow', String(openingIndex + 1));
  }
  function closeOpening() {
    if (openingTimer) clearInterval(openingTimer);
    openingTimer = null;
    openingPaused = false;
    cinematic.hidden = true;
    mainContent.inert = false;
    pageFooter.inert = false;
    document.querySelector('.topbar').inert = false;
    document.querySelector('.skip-link').inert = false;
    document.getElementById('explore').focus({ preventScroll: true });
  }
  function advanceOpening() {
    if (openingIndex < openingBeats.length - 1) {
      openingIndex += 1;
      renderOpeningBeat();
    } else {
      closeOpening();
    }
  }
  function startOpening() {
    if (openingTimer) clearInterval(openingTimer);
    openingTimer = null;
    openingIndex = 0;
    openingPaused = false;
    pauseOpening.textContent = reducedMotion.matches ? 'CONTINUE TO FLIGHT DECK' : 'PAUSE SEQUENCE';
    cinematic.hidden = false;
    mainContent.inert = true;
    pageFooter.inert = true;
    document.querySelector('.topbar').inert = true;
    document.querySelector('.skip-link').inert = true;
    renderOpeningBeat();
    skipOpening.focus({ preventScroll: true });
    if (!reducedMotion.matches)
      openingTimer = setInterval(advanceOpening, 4800);
  }
  function toggleOpeningPause() {
    if (reducedMotion.matches) { closeOpening(); return; }
    if (openingPaused) {
      openingPaused = false;
      pauseOpening.textContent = 'PAUSE SEQUENCE';
      openingTimer = setInterval(advanceOpening, 4800);
    } else {
      openingPaused = true;
      pauseOpening.textContent = 'RESUME SEQUENCE';
      if (openingTimer) clearInterval(openingTimer);
      openingTimer = null;
    }
  }
  skipOpening.addEventListener('click', closeOpening);
  pauseOpening.addEventListener('click', toggleOpeningPause);
  replayOpening.addEventListener('click', startOpening);
  document.addEventListener('keydown', event => {
    if (cinematic.hidden) return;
    if (event.key === 'Escape') { closeOpening(); return; }
    if (event.key === 'Tab') {
      event.preventDefault();
      (document.activeElement === skipOpening ? pauseOpening : skipOpening)
        .focus({ preventScroll: true });
    }
  });
  startOpening();

  const output = document.getElementById('output');
  const form = document.getElementById('command-form');
  const input = document.getElementById('command-input');
  const stateValue = document.getElementById('state-value');
  const outputValue = document.getElementById('output-value');
  const instanceValue = document.getElementById('instance-value');
  let state = 'Off';
  let energized = false;
  let registered = true;

  function line(message, kind = '') {
    const p = document.createElement('p');
    if (kind) p.className = kind;
    p.textContent = message;
    output.appendChild(p);
    output.scrollTop = output.scrollHeight;
  }
  function status() {
    stateValue.textContent = state.toUpperCase();
    outputValue.textContent = energized ? 'ENERGIZED' : 'DE-ENERGIZED';
    instanceValue.textContent = registered ? 'REGISTERED' : 'RELEASED';
  }
  function execute(raw) {
    const command = raw.trim().toLowerCase();
    if (!command) return;
    line('operator › ' + raw, 'muted');
    switch (command) {
      case 'help':
        line('COMMANDS: executors | activate | deactivate | status | reset | clear | quit');
        line('This is a browser-side teaching model, not a live .NET process.');
        break;
      case 'executors':
        line('REGISTERED EXECUTORS');
        line('  operator-light       FSM_API-backed Off/On operator light demonstration');
        line('Select it in the .NET host with: --executor operator-light');
        break;
      case 'activate':
        if (!registered) { line('SESSION RELEASED. Run reset to create a new illustrative instance.', 'warning'); break; }
        if (state === 'On') { line('NO CHANGE. State is already On.'); break; }
        state = 'On'; energized = true; line('TRANSITION  Off → On', 'success'); line('OnEnter  output context set to energized.');
        break;
      case 'deactivate':
        if (!registered) { line('SESSION RELEASED. Run reset to create a new illustrative instance.', 'warning'); break; }
        if (state === 'Off') { line('NO CHANGE. State is already Off.'); break; }
        state = 'Off'; energized = false; line('TRANSITION  On → Off', 'success'); line('OnEnter  output context set to de-energized.');
        break;
      case 'status':
        line('STATE=' + state + '  OUTPUT=' + (energized ? 'ENERGIZED' : 'DE-ENERGIZED') + '  INSTANCE=' + (registered ? 'REGISTERED' : 'RELEASED'));
        break;
      case 'reset':
        state = 'Off'; energized = false; registered = true; line('ILLUSTRATIVE INSTANCE RESET. Initial state: Off.', 'success');
        break;
      case 'clear':
        output.replaceChildren(); line('OUTPUT BUFFER CLEARED. Teaching model remains active.');
        break;
      case 'quit':
        registered = false; line('SESSION RELEASED. The illustrative instance is no longer active.', 'warning');
        break;
      default:
        line('UNKNOWN COMMAND. Type help to inspect the command surface.', 'warning');
    }
    status();
  }
  form.addEventListener('submit', event => {
    event.preventDefault();
    execute(input.value);
    input.value = '';
  });
  document.querySelectorAll('[data-command]').forEach(button => {
    button.addEventListener('click', () => {
      execute(button.dataset.command);
      input.focus();
    });
  });
  document.getElementById('explore').addEventListener('click', () => {
    document.getElementById('mission').scrollIntoView({behavior:matchMedia('(prefers-reduced-motion: reduce)').matches?'auto':'smooth'});
  });
  const backTop = document.getElementById('back-top');
  window.addEventListener('scroll', () => backTop.classList.toggle('visible', window.scrollY > 500), {passive:true});
  backTop.addEventListener('click', () => window.scrollTo({top:0,behavior:matchMedia('(prefers-reduced-motion: reduce)').matches?'auto':'smooth'}));
  const builderForm = document.getElementById('executor-builder');
  if (builderForm) {
    const builderId = document.getElementById('builder-id');
    const builderClass = document.getElementById('builder-class');
    const builderDescription = document.getElementById('builder-description');
    const executorCode = document.getElementById('executor-code');
    const registrationCode = document.getElementById('registration-code');
    const builderStatus = document.getElementById('builder-status');

    function normalizedExecutorId(value) {
      return value.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-+|-+$/g, '').slice(0, 48) || 'custom-executor';
    }
    function normalizedClassName(value) {
      const words = value.match(/[A-Za-z0-9]+/g) || [];
      let name = words.map(word => word.charAt(0).toUpperCase() + word.slice(1)).join('');
      if (!name) name = 'CustomExecutor';
      if (/^\d/.test(name)) name = 'Executor' + name;
      return name.slice(0, 48);
    }
    function generateExecutor() {
      const id = normalizedExecutorId(builderId.value);
      const className = normalizedClassName(builderClass.value);
      const description = (builderDescription.value || '').replace(/\s+/g, ' ').trim().slice(0, 120) || 'A domain-specific console executor.';
      builderId.value = id;
      builderClass.value = className;
      const code = [
        'internal sealed class ' + className + ' : IConsoleExecutor',
        '{',
        '    public string Name => ' + JSON.stringify(className) + ';',
        '    public string CurrentState => "Ready";',
        '',
        '    public void Start(TextWriter output)',
        '        => output.WriteLine(' + JSON.stringify(className + ' ready.') + ');',
        '',
        '    public void WriteHelp(TextWriter output)',
        '    {',
        '        output.WriteLine("COMMANDS");',
        '        output.WriteLine("  status    Inspect this executor");',
        '    }',
        '',
        '    public CommandResult Execute(string command, TextWriter output)',
        '    {',
        '        if (string.Equals(command, "status", StringComparison.OrdinalIgnoreCase))',
        '        {',
        '            output.WriteLine("STATE Ready");',
        '            return CommandResult.Continue;',
        '        }',
        '',
        '        return CommandResult.Unknown;',
        '    }',
        '',
        '    public void Dispose() { }',
        '}'
      ].join('\n');
      const registration = [
        '[' + JSON.stringify(id) + '] = new(',
        '    ' + JSON.stringify(id) + ',',
        '    ' + JSON.stringify(description) + ',',
        '    _ => new ' + className + '())'
      ].join('\n');
      executorCode.textContent = code;
      registrationCode.textContent = registration;
      builderStatus.textContent = 'Starter generated. Add the class and registration to your fork, then implement your domain commands and resource cleanup.';
      return { code, registration };
    }
    async function copyGenerated(element, label) {
      try {
        if (!navigator.clipboard || !navigator.clipboard.writeText)
          throw new Error('Clipboard access is unavailable in this browser context.');
        await navigator.clipboard.writeText(element.textContent);
        builderStatus.textContent = label + ' copied. Paste it into your repository and adapt the domain behavior.';
      } catch (error) {
        builderStatus.textContent = error.message + ' Select the code block and copy it manually.';
      }
    }
    builderForm.addEventListener('submit', event => {
      event.preventDefault();
      generateExecutor();
    });
    [builderId, builderClass, builderDescription].forEach(field =>
      field.addEventListener('input', generateExecutor));
    document.getElementById('copy-scaffold').addEventListener('click', () =>
      copyGenerated(executorCode, 'Executor scaffold'));
    document.getElementById('copy-registration').addEventListener('click', () =>
      copyGenerated(registrationCode, 'Catalog registration'));
    generateExecutor();
  }

  async function loadDownloadManifest() {
    const statusElement = document.getElementById('download-status');
    if (!statusElement) return;
    try {
      const response = await fetch('downloads/manifest.json', { cache: 'no-store' });
      if (!response.ok) throw new Error('Download manifest is not published yet.');
      const manifest = await response.json();
      if (manifest.schema !== 'consoleapp.download-manifest.v1' || !Array.isArray(manifest.packages))
        throw new Error('Download manifest has an unsupported format.');

      const expected = ['win-x64', 'linux-x64', 'osx-arm64'];
      for (const rid of expected) {
        const item = manifest.packages.find(entry => entry.rid === rid);
        if (!item || !Number.isSafeInteger(item.sizeBytes) || item.sizeBytes <= 0 ||
            !/^[a-f0-9]{64}$/i.test(item.sha256) || item.filename !== 'ConsoleApp-' + rid + '.zip')
          throw new Error('Package metadata is incomplete for ' + rid + '.');

        const link = document.querySelector('[data-download-rid="' + rid + '"]');
        const size = document.getElementById('size-' + rid);
        const checksum = document.getElementById('sha-' + rid);
        if (!link || !size || !checksum) continue;
        link.href = 'downloads/' + item.filename;
        link.download = item.filename;
        link.textContent = 'DOWNLOAD ' + rid.toUpperCase() + ' ↗';
        link.removeAttribute('aria-disabled');
        link.removeAttribute('tabindex');
        size.textContent = new Intl.NumberFormat('en-US').format(item.sizeBytes) + ' bytes (' +
          (item.sizeBytes / 1024 / 1024).toFixed(1) + ' MiB)';
        checksum.textContent = item.sha256;
      }
      statusElement.textContent = 'Package metadata loaded from source revision ' +
        String(manifest.sourceRevision || 'unknown').slice(0, 12) +
        '. Archive sizes and SHA-256 values are generated during the CI packaging step.';
    } catch (error) {
      statusElement.textContent = 'Downloads are not available in this published experience yet. ' +
        'The package links remain disabled until the reviewed artifact includes all platform archives and their metadata.';
    }
  }
  loadDownloadManifest();

  status();
})();