import React from 'react'
import ReactDOM from 'react-dom/client'
import { ConfigProvider } from 'antd'
import 'antd/dist/reset.css'
import App from './App'
import { BranchProvider } from './state/BranchContext'
import './styles.css'

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <ConfigProvider
      theme={{
        token: {
          colorPrimary: '#0f766e',
          colorInfo: '#0f766e',
<<<<<<< HEAD
          borderRadius: 9,
=======
          borderRadius: 6,
>>>>>>> origin/main
          fontFamily:
            "'Noto Sans Bengali', 'Hind Siliguri', 'Segoe UI', system-ui, -apple-system, sans-serif",
        },
        components: {
          Layout: {
            headerBg: '#0f766e',
            siderBg: '#ffffff',
          },
          Menu: {
            itemSelectedBg: '#ccfbf1',
            itemSelectedColor: '#0f766e',
          },
        },
      }}
    >
      <BranchProvider>
        <App />
      </BranchProvider>
    </ConfigProvider>
  </React.StrictMode>,
)
