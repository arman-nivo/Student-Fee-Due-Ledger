import { useCallback, useEffect, useState } from 'react'
import { Button, Card, Input, Space, Table, Tag, Typography } from 'antd'
import { SearchOutlined } from '@ant-design/icons'
import { useNavigate } from 'react-router-dom'
import { api } from '../api/client'
import type { StudentSummary } from '../api/types'
import ErrorAlert from '../components/ErrorAlert'
import { formatDhakaDate } from '../utils/dhakaTime'
import { formatMoney } from '../utils/money'

export default function StudentsPage() {
  const navigate = useNavigate()
  const [students, setStudents] = useState<StudentSummary[]>([])
  const [search, setSearch] = useState('')
  const [applied, setApplied] = useState('')
  const [error, setError] = useState<unknown>(null)
  const [loading, setLoading] = useState(false)

  const load = useCallback(async (term: string) => {
    setLoading(true)
    try {
      const result = await api.listStudents(term)
      setStudents(result)
      setError(null)
    } catch (err) {
      setError(err)
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    void load('')
  }, [load])

  return (
    <div>
      <ErrorAlert error={error} onClose={() => setError(null)} />

      <Card
        title="শিক্ষার্থী তালিকা"
        extra={
          <Space>
            <Input
              placeholder="নাম বা মোবাইল দিয়ে খুঁজুন"
              prefix={<SearchOutlined />}
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              onPressEnter={() => {
                setApplied(search)
                void load(search)
              }}
              style={{ width: 260 }}
              allowClear
            />
            <Button
              type="primary"
              onClick={() => {
                setApplied(search)
                void load(search)
              }}
            >
              খুঁজুন
            </Button>
          </Space>
        }
      >
        <Typography.Paragraph className="muted">
          {applied
            ? '"' + applied + '" দিয়ে খোঁজা হয়েছে, মোট ' + students.length + ' জন।'
            : 'সব শিক্ষার্থীর তালিকা, মোট ' + students.length + ' জন।'}
        </Typography.Paragraph>

        <Table
          rowKey="id"
          size="small"
          loading={loading}
          dataSource={students}
          onRow={(record) => ({
            onClick: () => navigate('/students/' + record.id),
            style: { cursor: 'pointer' },
          })}
          columns={[
            {
              title: 'নাম',
              dataIndex: 'name',
              render: (value: string, record: StudentSummary) => (
                <span>
                  {value} <Tag>{record.mobile}</Tag>
                </span>
              ),
            },
            { title: 'Program', dataIndex: 'programName' },
            { title: 'Branch', dataIndex: 'branchName' },
            {
              title: 'Discount',
              dataIndex: 'discountPercent',
              align: 'right' as const,
              render: (value: number) => value + '%',
            },
            {
              title: 'মোট payable',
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
              dataIndex: 'due',
              align: 'right' as const,
              render: (value: number) => (
                <span className={'amount ' + (value > 0 ? 'amount-due' : 'amount-paid')}>
                  {formatMoney(value)}
                </span>
              ),
            },
            {
              title: 'ভর্তির তারিখ',
              dataIndex: 'enrolledAt',
              render: (value: string) => formatDhakaDate(value),
            },
          ]}
        />
      </Card>
    </div>
  )
}
