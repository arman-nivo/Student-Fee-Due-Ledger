import type { ReactNode } from 'react'
<<<<<<< HEAD
import { Layout, Menu, Select, Alert, Spin, Typography } from 'antd'
=======
import { Layout, Menu, Select, Alert, Spin } from 'antd'
>>>>>>> origin/main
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
<<<<<<< HEAD
  { key: '/collection', icon: <CreditCardOutlined />, label: 'দৈনিক আদায়' },
  { key: '/due-report', icon: <PieChartOutlined />, label: 'বকেয়া রিপোর্ট' },
  { key: '/setup', icon: <SettingOutlined />, label: 'সেটআপ' },
=======
  { key: '/collection', icon: <CreditCardOutlined />, label: 'দৈনিক collection' },
  { key: '/due-report', icon: <PieChartOutlined />, label: 'Branch due report' },
  { key: '/setup', icon: <SettingOutlined />, label: 'Setup' },
>>>>>>> origin/main
]

export default function AppShell({ children }: { children: ReactNode }) {
  const navigate = useNavigate()
  const location = useLocation()
<<<<<<< HEAD
  const { branches, loading, error, selectedBranchId, selectedBranch, setSelectedBranchId, reloadBranches } = useBranches()
=======
  const { branches, loading, error, selectedBranchId, setSelectedBranchId, reloadBranches } = useBranches()
>>>>>>> origin/main

  const selectedKey =
    MENU_ITEMS.find((item) => location.pathname.startsWith(item.key))?.key || '/enrollment'

<<<<<<< HEAD
  const currentPage = MENU_ITEMS.find((item) => item.key === selectedKey)?.label

  return (
    <Layout style={{ minHeight: '100vh' }}>
      <Header className="app-header">
        <div className="brand-lockup">
          <div className="brand-mark"><BankOutlined /></div>
          <div className="app-title">
            শিক্ষার্থী ফি খাতা
            <small>ভর্তি, ফি আদায় ও বকেয়ার হিসাব</small>
          </div>
        </div>
        <div className="branch-picker">
          <span className="branch-picker-label">কাজের শাখা</span>
          <Select
            className="header-branch-select"
=======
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
>>>>>>> origin/main
            loading={loading}
            value={selectedBranchId ?? undefined}
            placeholder="branch নির্বাচন করুন"
            onChange={(value: string) => setSelectedBranchId(value)}
            options={branches.map((branch) => ({
              value: branch.id,
<<<<<<< HEAD
              label: branch.name + ' · ' + branch.receiptNumberPrefix,
=======
              label: branch.name + ' (code ' + branch.receiptNumberPrefix + ')',
>>>>>>> origin/main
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
<<<<<<< HEAD
                <Spin tip="লোড করা হচ্ছে..." />
=======
                <Spin size="large" />
                <div className="muted" style={{ marginTop: 12 }}>
                  লোড করা হচ্ছে...
                </div>
>>>>>>> origin/main
              </div>
            ) : (
              <>
                <Menu
<<<<<<< HEAD
                  className="main-nav"
=======
>>>>>>> origin/main
                  mode="horizontal"
                  selectedKeys={[selectedKey]}
                  items={MENU_ITEMS.map((item) => ({
                    ...item,
                    label: <Link to={item.key}>{item.label}</Link>,
                  }))}
                  onClick={({ key }) => navigate(key)}
                  style={{ marginBottom: 16, background: '#ffffff', padding: '0 8px' }}
                />
<<<<<<< HEAD
                <div className="page-context">
                  <Typography.Text className="page-context-label">আপনি এখন</Typography.Text>
                  <Typography.Title level={3}>{currentPage}</Typography.Title>
                  <Typography.Text className="muted">{selectedBranch ? selectedBranch.name : 'কাজের শাখা নির্বাচন করুন'}</Typography.Text>
                </div>
=======
>>>>>>> origin/main
                {children}
              </>
            )}
          </div>
        </Layout.Content>
      </Layout>
    </Layout>
  )
}
