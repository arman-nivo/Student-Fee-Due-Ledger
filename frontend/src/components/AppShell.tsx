import type { ReactNode } from 'react'
import { Layout, Menu, Select, Alert, Spin } from 'antd'
import {
  AppstoreOutlined,
  BankOutlined,
  CreditCardOutlined,
  PieChartOutlined,
  SettingOutlined,
  UsergroupAddOutlined,
} from '@ant-design/icons'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useBranches } from '../state/BranchContext'

const { Header } = Layout

const MENU_ITEMS = [
  { key: '/enrollment', icon: <UsergroupAddOutlined />, label: 'ভর্তি' },
  { key: '/students', icon: <AppstoreOutlined />, label: 'শিক্ষার্থী তালিকা' },
  { key: '/collection', icon: <CreditCardOutlined />, label: 'দৈনিক collection' },
  { key: '/due-report', icon: <PieChartOutlined />, label: 'Branch due report' },
  { key: '/setup', icon: <SettingOutlined />, label: 'Setup' },
]

export default function AppShell({ children }: { children: ReactNode }) {
  const navigate = useNavigate()
  const location = useLocation()
  const { branches, loading, error, selectedBranchId, setSelectedBranchId, reloadBranches } = useBranches()

  const selectedKey =
    MENU_ITEMS.find((item) => location.pathname.startsWith(item.key))?.key || '/enrollment'

  return (
    <Layout style={{ minHeight: '100vh' }}>
      <Header className="app-header">
        <div className="app-title">
          <BankOutlined /> Student Fee &amp; Due Ledger
          <small>Training institute fee collection</small>
        </div>
        <div className="branch-picker">
          <span className="branch-picker-label">আপনার branch:</span>
          <Select
            style={{ minWidth: 220 }}
            loading={loading}
            value={selectedBranchId ?? undefined}
            placeholder="branch নির্বাচন করুন"
            onChange={(value: string) => setSelectedBranchId(value)}
            options={branches.map((branch) => ({
              value: branch.id,
              label: branch.name + ' (code ' + branch.receiptNumberPrefix + ')',
            }))}
            notFoundContent="কোনো branch নেই। Setup থেকে branch তৈরি করুন।"
          />
        </div>
      </Header>

      <Layout>
        <Layout.Content>
          {error ? (
            <div className="page">
              <Alert
                type="error"
                showIcon
                message={error}
                action={
                  <a onClick={() => void reloadBranches()}>আবার চেষ্টা করুন</a>
                }
              />
            </div>
          ) : null}

          <div className="page">
            {loading && branches.length === 0 ? (
              <div style={{ textAlign: 'center', padding: 40 }}>
                <Spin size="large" />
                <div className="muted" style={{ marginTop: 12 }}>
                  লোড করা হচ্ছে...
                </div>
              </div>
            ) : (
              <>
                <Menu
                  mode="horizontal"
                  selectedKeys={[selectedKey]}
                  items={MENU_ITEMS.map((item) => ({
                    ...item,
                    label: <Link to={item.key}>{item.label}</Link>,
                  }))}
                  onClick={({ key }) => navigate(key)}
                  style={{ marginBottom: 16, background: '#ffffff', padding: '0 8px' }}
                />
                {children}
              </>
            )}
          </div>
        </Layout.Content>
      </Layout>
    </Layout>
  )
}
