import { useCallback, useEffect, useState } from 'react'
import { Button, Card, Col, DatePicker, Row, Select, Space, Statistic, Table, Tag, Typography } from 'antd'
import dayjs from 'dayjs'
import { api } from '../api/client'
import type { CollectionReport } from '../api/types'
import { useBranches } from '../state/BranchContext'
import ErrorAlert from '../components/ErrorAlert'
import { formatDhakaDateTime, todayDhaka } from '../utils/dhakaTime'
import { formatMoney } from '../utils/money'

export default function CollectionPage() {
  const { branches, selectedBranchId, setSelectedBranchId } = useBranches()
  const [branchId, setBranchId] = useState<string>(selectedBranchId ?? '')
  const [date, setDate] = useState<string>(todayDhaka())
  const [report, setReport] = useState<CollectionReport | null>(null)
  const [error, setError] = useState<unknown>(null)
  const [loading, setLoading] = useState(false)

  useEffect(() => {
    if (!branchId && selectedBranchId) setBranchId(selectedBranchId)
  }, [selectedBranchId, branchId])

  const load = useCallback(async () => {
    if (!branchId) return
    setLoading(true)
    try {
      const result = await api.getCollection(branchId, date)
      setReport(result)
      setError(null)
    } catch (err) {
      setError(err)
    } finally {
      setLoading(false)
    }
  }, [branchId, date])

  useEffect(() => {
    void load()
  }, [load])

  return (
    <div>
      <ErrorAlert error={error} onClose={() => setError(null)} />

      <Card style={{ marginBottom: 16 }}>
        <Row gutter={[12, 12]} align="middle">
          <Col xs={24} md={10}>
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
          </Col>
          <Col xs={24} md={10}>
            <Space wrap>
              <span>তারিখ:</span>
              <DatePicker
                style={{ width: 160 }}
                value={dayjs(date, 'YYYY-MM-DD')}
                onChange={(value) => setDate(value ? value.format('YYYY-MM-DD') : todayDhaka())}
                allowClear={false}
              />
              <Button onClick={() => void load()}>রিফ্রেশ</Button>
            </Space>
          </Col>
        </Row>
        <Typography.Paragraph className="muted" style={{ marginTop: 12, marginBottom: 0 }}>
          দিন হিসাব করা হয় বাংলাদেশ সময়ে (Asia/Dhaka, UTC+6)। কোনো payment টাকা নেওয়ার দিনে গোনা হয়,
          আর reversal উল্টো করার দিনে গোনা হয় - তাই পরের দিনে উল্টো করলেও আগের দিনের report বদলায় না।
        </Typography.Paragraph>
      </Card>

      <Row gutter={12} className="stat-row">
        <Col xs={24} md={8}>
          <Card size="small" title="মোট আদায়">
            <Statistic value={report?.grossCollected ?? 0} suffix="৳" />
          </Card>
        </Col>
        <Col xs={24} md={8}>
          <Card size="small" title="উল্টো করা টাকা">
            <Statistic value={report?.reversedAmount ?? 0} suffix="৳" valueStyle={{ color: '#b91c1c' }} />
          </Card>
        </Col>
        <Col xs={24} md={8}>
          <Card size="small" title="নিট collection">
            <Statistic value={report?.netCollected ?? 0} suffix="৳" valueStyle={{ color: '#047857' }} />
          </Card>
        </Col>
      </Row>

      <Card size="small" title="Payment (আদায়ের দিন অনুযায়ী)" style={{ marginBottom: 16 }}>
        <Table
          size="small"
          rowKey="id"
          loading={loading}
          pagination={false}
          locale={{ emptyText: 'এই দিনে কোনো payment নেই।' }}
          dataSource={report?.payments ?? []}
          columns={[
            {
              title: 'Receipt',
              dataIndex: 'receiptNumberText',
              render: (value: string) => <span className="mono">{value}</span>,
            },
            { title: 'শিক্ষার্থী', dataIndex: 'studentName' },
            {
              title: 'পরিমাণ',
              dataIndex: 'amount',
              align: 'right' as const,
              render: (value: number) => <span className="amount">{formatMoney(value)}</span>,
            },
            {
              title: 'সময়',
              dataIndex: 'receivedAt',
              render: (value: string) => formatDhakaDateTime(value),
            },
            {
              title: 'অবস্থা',
              dataIndex: 'reversed',
              render: (value: boolean) =>
                value ? <Tag color="red">পরে উল্টো হয়েছে</Tag> : <Tag color="green">চলমান</Tag>,
            },
          ]}
        />
      </Card>

      <Card size="small" title="Reversal (উল্টো করার দিন অনুযায়ী)">
        <Table
          size="small"
          rowKey="id"
          pagination={false}
          locale={{ emptyText: 'এই দিনে কোনো reversal নেই।' }}
          dataSource={report?.reversals ?? []}
          columns={[
            {
              title: 'Receipt',
              dataIndex: 'receiptNumberText',
              render: (value: string) => <span className="mono">{value}</span>,
            },
            { title: 'শিক্ষার্থী', dataIndex: 'studentName' },
            {
              title: 'পরিমাণ',
              dataIndex: 'amount',
              align: 'right' as const,
              render: (value: number) => (
                <span className="amount" style={{ color: '#b91c1c' }}>
                  -{formatMoney(value)}
                </span>
              ),
            },
            {
              title: 'সময়',
              dataIndex: 'reversedAt',
              render: (value: string) => formatDhakaDateTime(value),
            },
            { title: 'কারণ', dataIndex: 'reason' },
          ]}
        />
      </Card>
    </div>
  )
}
