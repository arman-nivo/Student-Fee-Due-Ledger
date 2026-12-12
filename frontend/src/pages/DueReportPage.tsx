import { useCallback, useEffect, useState } from 'react'
import { Card, Col, Row, Select, Space, Statistic, Table, Tag, Typography } from 'antd'
import { api } from '../api/client'
import type { DueReport } from '../api/types'
import { useBranches } from '../state/BranchContext'
import ErrorAlert from '../components/ErrorAlert'
import { formatMoney } from '../utils/money'

export default function DueReportPage() {
  const { branches, selectedBranchId, setSelectedBranchId } = useBranches()
  const [branchId, setBranchId] = useState<string>(selectedBranchId ?? '')
  const [report, setReport] = useState<DueReport | null>(null)
  const [error, setError] = useState<unknown>(null)
  const [loading, setLoading] = useState(false)

  useEffect(() => {
    if (!branchId && selectedBranchId) setBranchId(selectedBranchId)
  }, [selectedBranchId, branchId])

  const load = useCallback(async () => {
    if (!branchId) return
    setLoading(true)
    try {
      const result = await api.getDueReport(branchId)
      setReport(result)
      setError(null)
    } catch (err) {
      setError(err)
    } finally {
      setLoading(false)
    }
  }, [branchId])

  useEffect(() => {
    void load()
  }, [load])

  return (
    <div>
      <ErrorAlert error={error} onClose={() => setError(null)} />

      <Card style={{ marginBottom: 16 }}>
        <Space wrap>
          <span>Branch:</span>
          <Select
            style={{ minWidth: 220 }}
            value={branchId || undefined}
            placeholder="branch নির্বাচন করুন"
            onChange={(value: string) => {
              setBranchId(value)
              setSelectedBranchId(value)
            }}
            options={branches.map((branch) => ({ value: branch.id, label: branch.name }))}
          />
        </Space>
        <Typography.Paragraph className="muted" style={{ marginTop: 12, marginBottom: 0 }}>
          এই branch-এ ভর্তি হওয়া সব শিক্ষার্থীর বাকি টাকা, program অনুযায়ী ভাগ করে।
        </Typography.Paragraph>
      </Card>

      <Row gutter={12} className="stat-row">
        <Col xs={12} md={6}>
          <Card size="small" title="শিক্ষার্থী">
            <Statistic value={report?.studentCount ?? 0} />
          </Card>
        </Col>
        <Col xs={12} md={6}>
          <Card size="small" title="মোট দেনযোগ্য">
            <Statistic value={report?.totalPayable ?? 0} suffix="৳" />
          </Card>
        </Col>
        <Col xs={12} md={6}>
          <Card size="small" title="মোট জমা">
            <Statistic value={report?.totalPaid ?? 0} suffix="৳" valueStyle={{ color: '#047857' }} />
          </Card>
        </Col>
        <Col xs={12} md={6}>
          <Card size="small" title="মোট বাকি">
            <Statistic value={report?.totalDue ?? 0} suffix="৳" valueStyle={{ color: '#b45309' }} />
          </Card>
        </Col>
      </Row>

      <Card size="small" title="Program অনুযায়ী বাকি">
        <Table
          size="small"
          rowKey="programId"
          loading={loading}
          pagination={false}
          locale={{ emptyText: 'এই branch-এ কোনো শিক্ষার্থী নেই।' }}
          dataSource={report?.programs ?? []}
          columns={[
            {
              title: 'Program',
              dataIndex: 'programName',
              render: (value: string) => (
                <Space>
                  {value}
                  <Tag>{'শিক্ষার্থী'}</Tag>
                </Space>
              ),
            },
            {
              title: 'শিক্ষার্থী',
              dataIndex: 'studentCount',
              align: 'right' as const,
            },
            {
              title: 'দেনযোগ্য',
              dataIndex: 'totalPayable',
              align: 'right' as const,
              render: (value: number) => formatMoney(value),
            },
            {
              title: 'জমা',
              dataIndex: 'totalPaid',
              align: 'right' as const,
              render: (value: number) => (
                <span className="amount amount-paid">{formatMoney(value)}</span>
              ),
            },
            {
              title: 'বাকি',
              dataIndex: 'totalDue',
              align: 'right' as const,
              render: (value: number) => (
                <span className="amount amount-due">{formatMoney(value)}</span>
              ),
            },
          ]}
        />
      </Card>
    </div>
  )
}
