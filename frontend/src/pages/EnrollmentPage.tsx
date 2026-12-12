import { useEffect, useMemo, useState } from 'react'
import {
  Button,
  Card,
  Col,
  Form,
  Input,
  InputNumber,
  Row,
  Select,
  Statistic,
  Table,
  Tag,
  Typography,
  message,
} from 'antd'
import { api } from '../api/client'
import type { Program, StudentCourseView, StudentDetails } from '../api/types'
import { useBranches } from '../state/BranchContext'
import ErrorAlert from '../components/ErrorAlert'
import { allocateDiscount, calculateDiscount, formatMoney } from '../utils/money'

type FormValues = {
  name: string
  mobile: string
  branchId: string
  programId: string
  courseIds: string[]
  discountPercent: number
}

export default function EnrollmentPage() {
  const { branches, selectedBranchId } = useBranches()
  const [programs, setPrograms] = useState<Program[]>([])
  const [values, setValues] = useState<FormValues>({
    name: '',
    mobile: '',
    branchId: '',
    programId: '',
    courseIds: [],
    discountPercent: 0,
  })
  const [error, setError] = useState<unknown>(null)
  const [saving, setSaving] = useState(false)
  const [result, setResult] = useState<StudentDetails | null>(null)

  useEffect(() => {
    api
      .listPrograms()
      .then(setPrograms)
      .catch(setError)
  }, [])

  useEffect(() => {
    setValues((current) => ({
      ...current,
      branchId: current.branchId || selectedBranchId || '',
    }))
  }, [selectedBranchId])

  const selectedProgram = useMemo(
    () => programs.find((program) => program.id === values.programId) || null,
    [programs, values.programId],
  )

  const selectedCourses = useMemo(() => {
    if (!selectedProgram) return []
    return selectedProgram.courses.filter((course) => values.courseIds.includes(course.id))
  }, [selectedProgram, values.courseIds])

  const preview = useMemo(() => {
    const fees = selectedCourses.map((course) => course.fee)
    const totalFee = fees.reduce((sum, fee) => sum + fee, 0)
    const totalDiscount = calculateDiscount(totalFee, values.discountPercent || 0)
    const allocations = allocateDiscount(fees, values.discountPercent || 0)
    const rows: StudentCourseView[] = selectedCourses.map((course, index) => ({
      courseId: course.id,
      courseName: course.name,
      fee: course.fee,
      discount: allocations[index] ?? 0,
      payable: course.fee - (allocations[index] ?? 0),
    }))
    return {
      rows,
      totalFee,
      totalDiscount,
      totalPayable: totalFee - totalDiscount,
    }
  }, [selectedCourses, values.discountPercent])

  const submit = async () => {
    if (!values.branchId) {
      message.warning('প্রথমে branch নির্বাচন করুন।')
      return
    }
    if (!values.programId || values.courseIds.length === 0) {
      message.warning('Program ও অন্তত একটি course নির্বাচন করুন।')
      return
    }
    setSaving(true)
    setError(null)
    try {
      const student = await api.enrollStudent({
        name: values.name.trim(),
        mobile: values.mobile.trim(),
        branchId: values.branchId,
        programId: values.programId,
        courseIds: values.courseIds,
        discountPercent: values.discountPercent || 0,
      })
      setResult(student)
      message.success('ভর্তি সফল হয়েছে।')
      setValues((current) => ({
        ...current,
        name: '',
        mobile: '',
        courseIds: [],
        discountPercent: 0,
      }))
    } catch (err) {
      setError(err)
    } finally {
      setSaving(false)
    }
  }

  return (
    <div>
      <ErrorAlert error={error} onClose={() => setError(null)} />

      <Row gutter={[16, 16]}>
        <Col xs={24} lg={12}>
          <Card title="নতুন শিক্ষার্থী ভর্তি">
            <Form layout="vertical">
              <Row gutter={12}>
                <Col xs={24} md={12}>
                  <Form.Item label="শিক্ষার্থীর নাম" required>
                    <Input
                      placeholder="পুরো নাম লিখুন"
                      value={values.name}
                      onChange={(event) =>
                        setValues((current) => ({ ...current, name: event.target.value }))
                      }
                    />
                  </Form.Item>
                </Col>
                <Col xs={24} md={12}>
                  <Form.Item label="মোবাইল নম্বর" required>
                    <Input
                      placeholder="01712345678"
                      value={values.mobile}
                      onChange={(event) =>
                        setValues((current) => ({ ...current, mobile: event.target.value }))
                      }
                    />
                  </Form.Item>
                </Col>
              </Row>

              <Row gutter={12}>
                <Col xs={24} md={12}>
                  <Form.Item label="Branch" required>
                    <Select
                      value={values.branchId || undefined}
                      placeholder="branch নির্বাচন করুন"
                      onChange={(value: string) =>
                        setValues((current) => ({ ...current, branchId: value }))
                      }
                      options={branches.map((branch) => ({ value: branch.id, label: branch.name }))}
                    />
                  </Form.Item>
                </Col>
                <Col xs={24} md={12}>
                  <Form.Item label="Program" required>
                    <Select
                      value={values.programId || undefined}
                      placeholder="program নির্বাচন করুন"
                      onChange={(value: string) =>
                        setValues((current) => ({
                          ...current,
                          programId: value,
                          courseIds: [],
                        }))
                      }
                      options={programs.map((program) => ({
                        value: program.id,
                        label: program.name,
                      }))}
                    />
                  </Form.Item>
                </Col>
              </Row>

              <Form.Item label="Courses (একাধিক বেছে নেওয়া যাবে)" required>
                <Select
                  mode="multiple"
                  value={values.courseIds}
                  placeholder="course নির্বাচন করুন"
                  disabled={!selectedProgram}
                  onChange={(courseIds: string[]) =>
                    setValues((current) => ({ ...current, courseIds }))
                  }
                  options={(selectedProgram?.courses ?? []).map((course) => ({
                    value: course.id,
                    label: course.name + ' - ' + formatMoney(course.fee) + ' টাকা',
                  }))}
                />
              </Form.Item>

              <Form.Item label="Discount %">
                <InputNumber
                  min={0}
                  max={100}
                  step={0.5}
                  style={{ width: 200 }}
                  value={values.discountPercent}
                  onChange={(value: number | null) =>
                    setValues((current) => ({
                      ...current,
                      discountPercent: value ?? 0,
                    }))
                  }
                />
              </Form.Item>

              <Button type="primary" size="large" loading={saving} onClick={() => void submit()}>
                ভর্তি সংরক্ষণ করুন
              </Button>
            </Form>
          </Card>
        </Col>

        <Col xs={24} lg={12}>
          <Card title="Course-wise fee, discount ও payable">
            {preview.rows.length === 0 ? (
              <Typography.Text className="muted">
                Program ও course নির্বাচন করলে এখানে হিসাব দেখা যাবে।
              </Typography.Text>
            ) : (
              <>
                <Table
                  size="small"
                  pagination={false}
                  rowKey="courseId"
                  dataSource={preview.rows}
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
                      render: (value: number) => (
                        <span className="amount">{formatMoney(value)}</span>
                      ),
                    },
                  ]}
                />
                <Row gutter={12} className="stat-row" style={{ marginTop: 16 }}>
                  <Col span={8}>
                    <Statistic title="মোট fee" value={preview.totalFee} suffix="৳" />
                  </Col>
                  <Col span={8}>
                    <Statistic title="মোট discount" value={preview.totalDiscount} suffix="৳" />
                  </Col>
                  <Col span={8}>
                    <Statistic
                      title="দেনযোগ্য"
                      value={preview.totalPayable}
                      suffix="৳"
                      valueStyle={{ color: '#0f766e' }}
                    />
                  </Col>
                </Row>
                <Typography.Paragraph className="muted" style={{ marginBottom: 0 }}>
                  Discount হিসাব: মোট fee × discount% ÷ 100, ভাংশাপূর্ণ টাকায় round করা (ঠিক .৫ হলে
                  উপরে যায়)।
                </Typography.Paragraph>
              </>
            )}
          </Card>

          {result ? (
            <Card
              title="ভর্তি সফল"
              style={{ marginTop: 16 }}
              extra={<Tag color="green">{result.name}</Tag>}
            >
              <Row gutter={12} className="stat-row">
                <Col span={8}>
                  <Statistic title="মোট fee" value={result.totalFee} suffix="৳" />
                </Col>
                <Col span={8}>
                  <Statistic title="Discount" value={result.totalDiscount} suffix="৳" />
                </Col>
                <Col span={8}>
                  <Statistic
                    title="দেনযোগ্য"
                    value={result.totalPayable}
                    suffix="৳"
                    valueStyle={{ color: '#0f766e' }}
                  />
                </Col>
              </Row>
              <Table
                size="small"
                pagination={false}
                rowKey="courseId"
                dataSource={result.courses}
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
                    render: (value: number) => (
                      <span className="amount">{formatMoney(value)}</span>
                    ),
                  },
                ]}
              />
            </Card>
          ) : null}
        </Col>
      </Row>
    </div>
  )
}
