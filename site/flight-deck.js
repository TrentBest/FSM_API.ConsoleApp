(() => {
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
  status();
})();