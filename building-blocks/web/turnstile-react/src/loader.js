let loading;
export function loadTurnstile() {
  if (window.turnstile) return Promise.resolve(window.turnstile);
  if (loading) return loading;
  loading = new Promise((resolve, reject) => {
    const script = document.createElement('script');
    script.src = 'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit';
    script.async = true;
    script.nonce = document.querySelector('script[nonce]')?.nonce ?? '';
    const timer = window.setTimeout(failed, 15000);
    function failed() {
      clearTimeout(timer);
      script.remove();
      loading = undefined;
      reject(new Error('Challenge script unavailable'));
    }
    script.onerror = failed;
    script.onload = () => {
      clearTimeout(timer);
      if (window.turnstile) resolve(window.turnstile);
      else failed();
    };
    document.head.appendChild(script);
  });
  return loading;
}
