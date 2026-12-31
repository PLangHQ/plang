import App from './this.js';

declare global {
    interface Window { app: App }
}

window.app = new App();
window.app.screen.start();
