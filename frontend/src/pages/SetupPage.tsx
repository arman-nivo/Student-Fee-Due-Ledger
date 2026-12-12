import { useEffect, useState } from 'react'
import {
  Button,
  Card,
  Col,
  Divider,
  Form,
  Input,
  InputNumber,
  Popconfirm,
  Row,
  Space,
  Table,
  Tag,
  Typography,
  message,
} from 'antd'
import { DeleteOutlined, PlusOutlined, SaveOutlined } from '@ant-design/icons'
import { api } from '../api/client'
import type { Branch, Course, Program } from '../api/types'
import { useBranches } from '../state/BranchContext'
import ErrorAlert from '../components/ErrorAlert'
import { formatDhakaDate } from '../utils/dhakaTime'
import { formatMoney } from '../utils/money'

type CourseDraft = { name: string; fee: number }

export default function SetupPage() {
  const { reloadBranches } = useBranches()
  const [branches, setBranches] = useState<Branch[]>([])
  const [programs, setPrograms] = useState<Program[]>([])
  const [error, setError] = useState<unknown>(null)
  const [branchName, setBranchName] = useState('')
  const [programName, setProgramName] = useState('')
  const [courses, setCourses] = useState<CourseDraft[]>([{ name: '', fee: 0 }])
  const [savingBranch, setSavingBranch] = useState(false)
  const [savingProgram, setSavingProgram] = useState(false)
  const [feeEdits, setFeeEdits] = useState<Record<string, number>>({})
  const [savingCourseId, setSavingCourseId] = useState<string | null>(null)

  const load = async () => {
    try {
      const [branchList, programList] = await Promise.all([
        api.listBranches(),
        api.listPrograms(),
      ])
      setBranches(branchList)
      setPrograms(programList)
      setError(null)
    } catch (err) {
      setError(err)
    }
  }

  useEffect(() => {
    void load()
  }, [])

  const createBranch = async () => {
    if (!branchName.trim()) {
      message.warning('Branch-এর নাম লিখুন।')
      return
    }
    setSavingBranch(true)
    setError(null)
    try {
      await api.createBranch(branchName.trim())
      setBranchName('')
      await load()
      await reloadBranches()
      message.success('Branch তৈরি হয়েছে।')
    } catch (err) {
      setError(err)
    } finally {
      setSavingBranch(false)
    }
  }

  const createProgram = async () => {
    const clean = courses.filter((course) => course.name.trim().length > 0)
    if (!programName.trim()) {
      message.warning('Program-এর নাম লিখুন।')
      return
    }
    if (clean.length === 0) {
      message.warning('অন্তত একটি course-এর নাম লিখুন।')
      return
    }
    setSavingProgram(true)
    setError(null)
    try {
      await api.createProgram(
        programName.trim(),
        clean.map((course) => ({ name: course.name.trim(), fee: course.fee || 0 })),
      )
      setProgramName('')
      setCourses([{ name: '', fee: 0 }])
      await load()
      message.success('Program তৈরি হয়েছে।')
    } catch (err) {
      setError(err)
    } finally {
      setSavingProgram(false)
    }
  }

  const saveFee = async (course: Course) => {
    const fee = feeEdits[course.id]
    if (fee === undefined) return
    setSavingCourseId(course.id)
    setError(null)
    try {
      await api.updateCourseFee(course.id, fee)
      setFeeEdits((current) => {
        const next = { ...current }
        delete next[course.id]
        return next
      })
      await load()
      message.success('Fee আপডেট হয়েছে। আগের ভর্তি হওয়া শিক্ষার্থীদের হিসাব অপরিবর্তিত আছে।')
    } catch (err) {
      setError(err)
    } finally {
      setSavingCourseId(null)
    }
  }

  const programRows = programs.map((program) => ({
    key: program.id,
    id: program.id,
    program: program.name,
    courses: (
      <div>
        {program.courses.map((course) => (
          <Row key={course.id} gutter={[8, 8]} align="middle" style={{ marginBottom: 8 }}>
            <Col flex="auto">
              <Space>
                <span>{course.name}</span>
                <Tag color="green">{formatMoney(course.fee)} টাকা</Tag>
              </Space>
            </Col>
            <Col>
              <Space>
                <InputNumber
                  min={0}
                  step={100}
                  value={feeEdits[course.id] ?? course.fee}
                  onChange={(value: number | null) =>
                    setFeeEdits((current) => ({ ...current, [course.id]: value ?? course.fee }))
                  }
                  style={{ width: 130 }}
                />
                <Button
                  icon={<SaveOutlined />}
                  loading={savingCourseId === course.id}
                  disabled={feeEdits[course.id] === undefined}
                  onClick={() => void saveFee(course)}
                >
                  Fee সংরক্ষণ
                </Button>
              </Space>
            </Col>
          </Row>
        ))}
      </div>
    ),
  }))

  return (
    <div>
      <ErrorAlert error={error} onClose={() => setError(null)} />

      <Card title="Branch তৈরি" style={{ marginBottom: 16 }}>
        <Row gutter={[12, 12]} align="middle">
          <Col xs={24} md={14}>
            <Input
              placeholder="যেমন: ধানমন্ডি শাখা"
              value={branchName}
              onChange={(event) => setBranchName(event.target.value)}
              onPressEnter={() => void createBranch()}
            />
          </Col>
          <Col>
            <Button type="primary" loading={savingBranch} onClick={() => void createBranch()}>
              Branch যোগ করুন
            </Button>
          </Col>
        </Row>
        <Typography.Paragraph className="muted" style={{ marginTop: 12, marginBottom: 0 }}>
          প্রতিটি branch-এর একটি ৩ সংখ্যার code থাকে। এই code receipt নম্বরের প্রথম ৩ সংখ্যা, তাই
          receipt দেখেই বোঝা যায় টাকা কোন branch-এ নেওয়া হয়েছিল।
        </Typography.Paragraph>
        <Table
          style={{ marginTop: 16 }}
          size="small"
          pagination={false}
          rowKey="id"
          dataSource={branches}
          columns={[
            { title: 'Branch', dataIndex: 'name' },
            { title: 'Code', dataIndex: 'code', width: 90 },
            {
              title: 'Receipt শুরু',
              dataIndex: 'receiptNumberPrefix',
              width: 120,
              render: (value: string) => <span className="mono">{value}0000000</span>,
            },
            { title: 'তৈরি', dataIndex: 'createdAt', width: 150, render: formatDhakaDate },
          ]}
        />
      </Card>

      <Card title="Program ও course তৈরি" style={{ marginBottom: 16 }}>
        <Form layout="vertical">
          <Form.Item label="Program-এর নাম">
            <Input
              placeholder="যেমন: Web Development - Spring 2027 Batch"
              value={programName}
              onChange={(event) => setProgramName(event.target.value)}
            />
          </Form.Item>
        </Form>
        <Divider orientation="left" plain>
          Courses
        </Divider>
        {courses.map((course, index) => (
          <Row key={index} gutter={[8, 8]} align="middle" style={{ marginBottom: 8 }}>
            <Col xs={24} md={12}>
              <Input
                placeholder="Course-এর নাম"
                value={course.name}
                onChange={(event) => {
                  const next = courses.slice()
                  next[index] = { ...next[index], name: event.target.value }
                  setCourses(next)
                }}
              />
            </Col>
            <Col xs={12} md={7}>
              <InputNumber
                min={0}
                step={100}
                style={{ width: '100%' }}
                value={course.fee}
                onChange={(value: number | null) => {
                  const next = courses.slice()
                  next[index] = { ...next[index], fee: value ?? 0 }
                  setCourses(next)
                }}
                placeholder="Fee"
              />
            </Col>
            <Col>
              <Popconfirm
                title="Course সরানো হবে?"
                onConfirm={() => setCourses(courses.filter((_, i) => i !== index))}
              >
                <Button icon={<DeleteOutlined />} disabled={courses.length === 1} />
              </Popconfirm>
            </Col>
          </Row>
        ))}
        <Space style={{ marginTop: 8 }}>
          <Button
            icon={<PlusOutlined />}
            onClick={() => setCourses([...courses, { name: '', fee: 0 }])}
          >
            Course যোগ করুন
          </Button>
          <Button type="primary" loading={savingProgram} onClick={() => void createProgram()}>
            Program সংরক্ষণ করুন
          </Button>
        </Space>
      </Card>

      <Card title="Program ও course-এর fee">
        <Table
          size="small"
          pagination={false}
          rowKey="id"
          dataSource={programRows}
          columns={[
            { title: 'Program', dataIndex: 'program', width: 260 },
            { title: 'Courses ও fee', dataIndex: 'courses' },
          ]}
        />
        <Typography.Paragraph className="muted" style={{ marginTop: 12, marginBottom: 0 }}>
          Fee বদলালে কেবল নতুন ভর্তির হিসাব বদলাবে। আগে ভর্তি হওয়া শিক্ষার্থীদের fee, discount,
          payable বা due কোনোভাবেই বদলায় না।
        </Typography.Paragraph>
      </Card>
    </div>
  )
}
