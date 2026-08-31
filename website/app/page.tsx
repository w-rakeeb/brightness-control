import Image from "next/image";

const downloadUrl =
  "https://github.com/w-rakeeb/brightness-control/releases/latest/download/BrightnessControl.exe";
const repositoryUrl = "https://github.com/w-rakeeb/brightness-control";

const MonitorIcon = () => (
  <svg viewBox="0 0 24 24" aria-hidden="true">
    <rect x="3" y="4" width="18" height="13" rx="2" />
    <path d="M8 21h8M12 17v4" />
  </svg>
);

const SparkIcon = () => (
  <svg viewBox="0 0 24 24" aria-hidden="true">
    <path d="M12 3v3M12 18v3M3 12h3M18 12h3M5.6 5.6l2.1 2.1M16.3 16.3l2.1 2.1M18.4 5.6l-2.1 2.1M7.7 16.3l-2.1 2.1" />
    <circle cx="12" cy="12" r="3.7" />
  </svg>
);

const SaveIcon = () => (
  <svg viewBox="0 0 24 24" aria-hidden="true">
    <path d="M5 4h12l2 2v14H5z" />
    <path d="M8 4v6h8V4M8 20v-6h8v6" />
  </svg>
);

const WindowsIcon = () => (
  <svg viewBox="0 0 24 24" aria-hidden="true">
    <path d="M3 5.2 11 4v7H3zM12.2 3.8 21 2.5V11h-8.8zM3 12.2h8v7L3 18zM12.2 12.2H21v8.6l-8.8-1.3z" />
  </svg>
);

const DownloadIcon = () => (
  <svg viewBox="0 0 24 24" aria-hidden="true">
    <path d="M12 3v12M7.5 10.5 12 15l4.5-4.5M4 20h16" />
  </svg>
);

const ArrowIcon = () => (
  <svg viewBox="0 0 20 20" aria-hidden="true">
    <path d="M4 10h12M11 5l5 5-5 5" />
  </svg>
);

const CheckIcon = () => (
  <svg viewBox="0 0 20 20" aria-hidden="true">
    <path d="m4 10 3.5 3.5L16 5.5" />
  </svg>
);

export default function Home() {
  return (
    <main>
      <div className="ambient ambient-one" />
      <div className="ambient ambient-two" />

      <header className="site-header shell">
        <a className="brand" href="#top" aria-label="Brightness Control home">
          <span className="brand-mark" aria-hidden="true">
            <span />
          </span>
          <span>Brightness Control</span>
        </a>
        <nav aria-label="Primary navigation">
          <a href="#features">Features</a>
          <a href="#compatibility">Compatibility</a>
          <a className="nav-github" href={repositoryUrl} target="_blank" rel="noreferrer">
            GitHub
            <ArrowIcon />
          </a>
        </nav>
      </header>

      <section className="hero shell" id="top">
        <div className="hero-copy">
          <div className="eyebrow">
            <span className="live-dot" />
            Free, open source, and portable
          </div>
          <h1>
            Every monitor.
            <span>Exactly your brightness.</span>
          </h1>
          <p className="hero-lede">
            Control every compatible display independently from one clean Windows app. No menus,
            no installation, no fuss.
          </p>
          <div className="hero-actions">
            <a className="button button-primary" href={downloadUrl}>
              <WindowsIcon />
              Download for Windows
              <DownloadIcon />
            </a>
            <a className="button button-secondary" href={repositoryUrl} target="_blank" rel="noreferrer">
              View source
              <ArrowIcon />
            </a>
          </div>
          <div className="download-meta">
            <span><CheckIcon /> Windows 10 &amp; 11</span>
            <span><CheckIcon /> No installer</span>
            <span><CheckIcon /> MIT licensed</span>
          </div>
        </div>

        <div className="hero-visual" aria-label="Brightness Control app preview">
          <div className="window-glow" />
          <div className="app-window">
            <div className="window-bar">
              <div className="window-title">
                <span className="mini-mark"><span /></span>
                BRIGHTNESS CONTROL
              </div>
              <div className="window-actions"><i /><i /></div>
            </div>
            <Image
              src="/screenshots/brightness-control-main.jpg"
              alt="Brightness Control with independent controls for KOORUI and MSI monitors"
              width={720}
              height={400}
              priority
              sizes="(max-width: 900px) 92vw, 48vw"
            />
          </div>
          <div className="floating-chip chip-top">
            <span>2</span>
            displays detected
          </div>
          <div className="floating-chip chip-bottom">
            <span className="chip-icon"><SparkIcon /></span>
            Live hardware control
          </div>
        </div>
      </section>

      <section className="proof shell" aria-label="Product highlights">
        <div><strong>DDC/CI</strong><span>Native hardware control</span></div>
        <div><strong>1–3+</strong><span>Displays detected automatically</span></div>
        <div><strong>0 MB</strong><span>Installed footprint</span></div>
        <div><strong>100%</strong><span>Free and open source</span></div>
      </section>

      <section className="section shell" id="features">
        <div className="section-heading">
          <span className="kicker">The simple way to stay comfortable</span>
          <h2>Built around your displays.</h2>
          <p>Everything you need to manage brightness, without the clutter you don&apos;t.</p>
        </div>
        <div className="feature-grid">
          <article className="feature-card featured-card">
            <div className="feature-icon"><MonitorIcon /></div>
            <h3>Automatic detection</h3>
            <p>Connect a monitor and Brightness Control finds its brand, model, and hardware controls.</p>
            <div className="monitor-stack" aria-hidden="true">
              <div><span>KOORUI</span><strong>G2722P</strong><i>50%</i></div>
              <div><span>MSI</span><strong>G243</strong><i>72%</i></div>
              <div><span>DELL</span><strong>U2723QE</strong><i>38%</i></div>
            </div>
          </article>
          <article className="feature-card">
            <div className="feature-icon"><SparkIcon /></div>
            <h3>Live adjustment</h3>
            <p>Brightness changes instantly while you drag. Smooth, direct, and made for everyday use.</p>
            <div className="demo-slider" aria-hidden="true"><span /><i /></div>
          </article>
          <article className="feature-card">
            <div className="feature-icon"><SaveIcon /></div>
            <h3>Your perfect defaults</h3>
            <p>Save a preferred level for each display and optionally restore it every time the app starts.</p>
            <div className="default-pill" aria-hidden="true"><CheckIcon /> Defaults saved</div>
          </article>
        </div>
      </section>

      <section className="control-section shell">
        <div className="settings-visual">
          <div className="settings-frame">
            <Image
              src="/screenshots/brightness-control-settings.jpg"
              alt="Brightness Control settings for startup reset and saved defaults"
              width={500}
              height={474}
              sizes="(max-width: 900px) 90vw, 42vw"
            />
          </div>
          <div className="settings-orbit orbit-one" />
          <div className="settings-orbit orbit-two" />
        </div>
        <div className="control-copy">
          <span className="kicker">Make it yours</span>
          <h2>Set it once. Keep it right.</h2>
          <p>
            Save the brightness that feels right for each monitor. Restore your setup on demand or
            automatically when Brightness Control starts.
          </p>
          <ul>
            <li><CheckIcon /><span><strong>Personal defaults</strong> for every monitor</span></li>
            <li><CheckIcon /><span><strong>Startup reset</strong> using your chosen behavior</span></li>
            <li><CheckIcon /><span><strong>Factory restore</strong> when you need a clean slate</span></li>
            <li><CheckIcon /><span><strong>Sync</strong> changes made with monitor buttons</span></li>
          </ul>
        </div>
      </section>

      <section className="section shell how-section">
        <div className="section-heading compact-heading">
          <span className="kicker">Ready in seconds</span>
          <h2>Download. Open. Adjust.</h2>
        </div>
        <div className="steps">
          <article><span>01</span><h3>Download</h3><p>Get the single portable executable from GitHub.</p></article>
          <div className="step-line" />
          <article><span>02</span><h3>Launch</h3><p>Open the app. Your connected displays appear automatically.</p></article>
          <div className="step-line" />
          <article><span>03</span><h3>Adjust</h3><p>Move each slider and enjoy a more comfortable workspace.</p></article>
        </div>
      </section>

      <section className="compatibility shell" id="compatibility">
        <div className="compat-copy">
          <span className="kicker">Works where you work</span>
          <h2>Made for modern Windows setups.</h2>
          <p>
            Brightness Control uses your monitor&apos;s DDC/CI hardware interface over common display
            connections. It supports single-display desks and larger multi-monitor setups alike.
          </p>
          <a href={`${repositoryUrl}#troubleshooting`} target="_blank" rel="noreferrer">
            Read compatibility notes <ArrowIcon />
          </a>
        </div>
        <div className="compat-panel">
          <div className="windows-badge"><WindowsIcon /></div>
          <div><span>Operating systems</span><strong>Windows 10 · Windows 11</strong></div>
          <div><span>Connections</span><strong>HDMI · DisplayPort · USB-C</strong></div>
          <div><span>Requirement</span><strong>DDC/CI enabled monitor</strong></div>
        </div>
      </section>

      <section className="cta shell">
        <div className="cta-glow" />
        <span className="kicker">A brighter way to work</span>
        <h2>Your displays, finally in sync with you.</h2>
        <p>Free, portable, and ready whenever your eyes need a change.</p>
        <a className="button button-light" href={downloadUrl}>
          <WindowsIcon /> Download Brightness Control <DownloadIcon />
        </a>
      </section>

      <footer className="footer shell">
        <a className="brand" href="#top">
          <span className="brand-mark" aria-hidden="true"><span /></span>
          <span>Brightness Control</span>
        </a>
        <p>Built by Wrakeeb.</p>
        <div><a href={repositoryUrl}>GitHub</a><a href={`${repositoryUrl}/releases`}>Releases</a><a href={`${repositoryUrl}/blob/main/LICENSE`}>License</a></div>
      </footer>
    </main>
  );
}
