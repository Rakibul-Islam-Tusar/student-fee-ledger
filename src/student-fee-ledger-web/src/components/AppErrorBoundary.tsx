import { Component, type ErrorInfo, type ReactNode } from 'react'

type Props = { children: ReactNode }
type State = { hasError: boolean }

export class AppErrorBoundary extends Component<Props, State> {
  state: State = { hasError: false }

  static getDerivedStateFromError(): State {
    return { hasError: true }
  }

  componentDidCatch(error: Error, info: ErrorInfo) {
    console.error('Unhandled application error', error, info)
  }

  render() {
    if (!this.state.hasError) return this.props.children
    return (
      <main className="app-content">
        <section className="module-page">
          <div className="error-message">
            The application encountered an unexpected error.
          </div>
          <button type="button" onClick={() => window.location.reload()}>
            Reload application
          </button>
        </section>
      </main>
    )
  }
}
