import { useCallback, useEffect, useRef, useState } from 'react'
import {
  Alert,
  Button,
  Card,
  Col,
  DatePicker,
  Descriptions,
  Form,
  Input,
  InputNumber,
  Modal,
  Row,
  Statistic,
  Table,
  Tag,
  Typography,
  message,
} from 'antd'
import { useNavigate, useParams } from 'react-router-dom'
import dayjs from 'dayjs'
import { api } from '../api/client'
import type { PaymentView, StudentDetails } from '../api/types'
import { useBranches } from '../state/BranchContext'
import ErrorAlert from '../components/ErrorAlert'
import { formatDhakaDateTime, dhakaWallClockToIso, nowDhakaForInput } from '../utils/dhakaTime'
import { formatMoney, newIdempotencyKey } from '../utils/money'

export default function StudentDetailsPage() {
  const params = useParams()
  const studentId = params.studentId ?? ''
  const navigate = useNavigate()
  const { selectedBranchId, branches } = useBranches()

  const [student, setStudent] = useState<StudentDetails | null>(null)
  const [error, setError] = useState<unknown>(null)
  const [loading, setLoading] = useState(true)
  const [amount, setAmount] = useState<number>(0)
  const [takenAt, setTakenAt] = useState<string>(nowDhakaForInput())
  const [paying, setPaying] = useState(false)
  const [reverseTarget, setReverseTarget] = useState<PaymentView | null>(null)
  const [reverseReason, setReverseReason] = useState('')
  const [reversing, setReversing] = useState(false)

  const paymentKey = useRef<string>(newIdempotencyKey())
  const reversalKey = useRef<string>(newIdempotencyKey())

  const load = useCallback(async () => {
    setLoading(true)
    try {
      const result = await api.getStudent(studentId)
      setStudent(result)
      setError(null)
      setAmount(result.due > 0 ? result.due : 0)
    } catch (err) {
      setError(err)
    } finally {
      setLoading(false)
    }
  }, [studentId])

  useEffect(() => {
    void load()
  }, [load])

  const takePayment = async () => {
    if (!student) return
    if (!selectedBranchId) {
      message.warning('প্রথমে উপরে থেকে branch নির্বাচন করুন।')
      return
    }
    if (!amount || amount <= 0) {
      message.warning('টাকার পরিমাণ লিখুন।')
      return
    }
    if (amount > student.due) {
      message.warning('বাকি টাকার চেয়ে বেশি টাকা নেওয়া যাবে না।')
      return
    }

    setPaying(true)
    setError(null)
    try {
      const receivedAt = takenAt ? dhakaWallClockToIso(takenAt) : null
      const payment = await api.takePayment(
        student.id,
        { amount, branchId: selectedBranchId, receivedAt },
        paymentKey.current,
      )
      paymentKey.current = newIdempotencyKey()
      setTakenAt(nowDhakaForInput())
      message.success('টাকা নেওয়া হয়েছে। Receipt: ' + payment.receiptNumberText)
      await load()
    } catch (err) {
      setError(err)
    } finally {
      setPaying(false)
    }
  }

  const reversePayment = async () => {
    if (!reverseTarget) return
    if (reverseReason.trim().length === 0) {
      message.warning('উল্টো করার কারণ লিখুন।')
      return
    }
    setReversing(true)
    setError(null)
    try {
      await api.reversePayment(
        reverseTarget.id,
        { reason: reverseReason.trim() },
        reversalKey.current,
      )
      reversalKey.current = newIdempotencyKey()
      setReverseTarget(null)
      setReverseReason('')
      message.success('Payment উল্টো করা হয়েছে।')
      await load()
    } catch (err) {
      setError(err)
    } finally {
      setReversing(false)
    }
  }

  return (
    <div>
      <ErrorAlert error={error} onClose={() => setError(null)} />

      <Card
        title={student ? student.name : 'শিক্ষার্থীর বিবরণ'}
        loading={loading}
        extra={
          <Button onClick={() => navigate('/students')}>তালিকায় ফিরে যান</Button>
        }
      >
        {student ? (
          <>
            <Descriptions bordered size="small" column={3} style={{ marginBottom: 16 }}>
              <Descriptions.Item label="মোবাইল">{student.mobile}</Descriptions.Item>
              <Descriptions.Item label="Program">{student.programName}</Descriptions.Item>
              <Descriptions.Item label="Branch">{student.branchName}</Descriptions.Item>
              <Descriptions.Item label="Discount">{student.discountPercent}%</Descriptions.Item>
              <Descriptions.Item label="ভর্তির সময়">
                {formatDhakaDateTime(student.enrolledAt)}
              </Descriptions.Item>
              <Descriptions.Item label="মোট টাকা">
                {formatMoney(student.totalFee)} টাকা
              </Descriptions.Item>
            </Descriptions>

            <Row gutter={12} className="stat-row">
              <Col xs={12} md={6}>
                <Statistic title="মোট fee" value={student.totalFee} suffix="৳" />
              </Col>
              <Col xs={12} md={6}>
                <Statistic title="Discount" value={student.totalDiscount} suffix="৳" />
              </Col>
              <Col xs={12} md={6}>
                <Statistic title="দেনযোগ্য" value={student.totalPayable} suffix="৳" />
              </Col>
              <Col xs={12} md={6}>
                <Statistic
                  title="জমা"
                  value={student.totalPaid}
                  suffix="৳"
                  valueStyle={{ color: '#047857' }}
                />
              </Col>
              <Col xs={12} md={6}>
                <Statistic
                  title="বাকি (due)"
                  value={student.due}
                  suffix="৳"
                  valueStyle={{ color: student.due > 0 ? '#b45309' : '#047857' }}
                />
              </Col>
            </Row>

            <Card size="small" title="Course-wise fee, discount ও payable" style={{ marginBottom: 16 }}>
              <Table
                size="small"
                pagination={false}
                rowKey="courseId"
                dataSource={student.courses}
                columns={[
                  { title: 'Course', dataIndex: 'courseName' },
                  {
                    title: 'Fee',
                    dataIndex: 'fee',
                    align: 'right' as const,
                    render: (value: number) => formatMoney(value),
                  },
                  {
                    title: 'Discount',
                    dataIndex: 'discount',
                    align: 'right' as const,
                    render: (value: number) => formatMoney(value),
                  },
                  {
                    title: 'Payable',
                    dataIndex: 'payable',
                    align: 'right' as const,
                    render: (value: number) => <span className="amount">{formatMoney(value)}</span>,
                  },
                ]}
              />
            </Card>

            <Card
              size="small"
              title="টাকা নাও"
              style={{ marginBottom: 16 }}
              extra={
                <Typography.Text className="muted">
                  বাকি: {formatMoney(student.due)} টাকা
                </Typography.Text>
              }
            >
              {student.due <= 0 ? (
                <Alert
                  type="success"
                  showIcon
                  message="এই শিক্ষার্থীর সব টাকা জমা হয়েছে। এখন আর টাকা নেওয়া যাবে না।"
                />
              ) : (
                <Form layout="vertical">
                  <Row gutter={12} align="bottom">
                    <Col xs={24} md={8}>
                      <Form.Item label="টাকার পরিমাণ" required>
                        <InputNumber
                          min={1}
                          max={student.due}
                          style={{ width: '100%' }}
                          value={amount}
                          onChange={(value: number | null) => setAmount(value ?? 0)}
                        />
                      </Form.Item>
                    </Col>
                    <Col xs={24} md={10}>
                      <Form.Item label="টাকা নেওয়ার সময় (ঢাকা সময়, ঐচ্ছিক)">
                        <DatePicker
                          showTime={{ format: 'HH:mm' }}
                          format="YYYY-MM-DD HH:mm"
                          style={{ width: '100%' }}
                          value={takenAt ? dayjs(takenAt, 'YYYY-MM-DD HH:mm') : null}
                          onChange={(value) =>
                            setTakenAt(value ? value.format('YYYY-MM-DD HH:mm') : '')
                          }
                          disabledDate={(current) => current && current > dayjs().endOf('day')}
                        />
                      </Form.Item>
                    </Col>
                    <Col>
                      <Button
                        type="primary"
                        size="large"
                        loading={paying}
                        disabled={paying}
                        onClick={() => void takePayment()}
                      >
                        টাকা নাও
                      </Button>
                    </Col>
                  </Row>
                  <Typography.Paragraph className="muted" style={{ marginBottom: 0 }}>
                    টাকা নেওয়া হবে{' '}
                    {selectedBranchId
                      ? branches.find((branch) => branch.id === selectedBranchId)?.name
                      : 'নির্বাচিত branch'}{' '}
                    শাখায়। বাকি টাকার চেয়ে বেশি টাকা নেওয়া যাবে না।
                  </Typography.Paragraph>
                </Form>
              )}
            </Card>

            <Card size="small" title="Payment ও reversal">
              <Table
                size="small"
                rowKey="id"
                pagination={false}
                dataSource={student.payments}
                locale={{ emptyText: 'এখনো কোনো payment নেই।' }}
                columns={[
                  {
                    title: 'Receipt',
                    dataIndex: 'receiptNumberText',
                    render: (value: string) => <span className="mono">{value}</span>,
                  },
                  {
                    title: 'পরিমাণ',
                    dataIndex: 'amount',
                    align: 'right' as const,
                    render: (value: number) => (
                      <span className="amount">{formatMoney(value)}</span>
                    ),
                  },
                  {
                    title: 'সময়',
                    dataIndex: 'receivedAt',
                    render: (value: string) => formatDhakaDateTime(value),
                  },
                  { title: 'Branch', dataIndex: 'branchName' },
                  {
                    title: 'অবস্থা',
                    dataIndex: 'reversed',
                    render: (value: boolean) =>
                      value ? (
                        <Tag color="red">উল্টো হয়েছে</Tag>
                      ) : (
                        <Tag color="green">চলমান</Tag>
                      ),
                  },
                  {
                    title: 'কারণ',
                    dataIndex: 'reversalReason',
                    render: (value: string | null) => value || '-',
                  },
                  {
                    title: 'অ্যাকশন',
                    key: 'action',
                    render: (_: unknown, record: PaymentView) =>
                      record.reversed ? (
                        <Typography.Text className="muted">-</Typography.Text>
                      ) : (
                        <Button
                          danger
                          size="small"
                          onClick={() => {
                            setReverseTarget(record)
                            setReverseReason('')
                          }}
                        >
                          Reverse
                        </Button>
                      ),
                  },
                ]}
              />
            </Card>
          </>
        ) : null}
      </Card>

      <Modal
        title="Payment উল্টো করা"
        open={Boolean(reverseTarget)}
        onCancel={() => setReverseTarget(null)}
        onOk={() => void reversePayment()}
        okText="উল্টো করুন"
        cancelText="বাতিল"
        confirmLoading={reversing}
        okButtonProps={{ danger: true }}
      >
        <Typography.Paragraph>
          Receipt {reverseTarget?.receiptNumberText} - {formatMoney(reverseTarget?.amount ?? 0)} টাকা
        </Typography.Paragraph>
        <Form layout="vertical">
          <Form.Item label="কারণ (আবশ্যক)" required>
            <Input.TextArea
              rows={3}
              value={reverseReason}
              onChange={(event) => setReverseReason(event.target.value)}
              placeholder="যেমন: ভুল করে টাকা নেওয়া হয়েছে"
            />
          </Form.Item>
        </Form>
        <Typography.Paragraph className="muted" style={{ marginBottom: 0 }}>
          Payment মুছে ফেলা যায় না। উল্টো করলে নতুন একটি রেকর্ড তৈরি হয় এবং সেই দিনের collection
          report-এ উল্টো করা টাকা যোগ হয়।
        </Typography.Paragraph>
      </Modal>
    </div>
  )
}
