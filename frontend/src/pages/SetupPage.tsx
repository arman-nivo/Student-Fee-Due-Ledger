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
<<<<<<< HEAD
import { DeleteOutlined, EditOutlined, PlusOutlined, SaveOutlined, CloseOutlined } from '@ant-design/icons'
=======
import { DeleteOutlined, PlusOutlined, SaveOutlined } from '@ant-design/icons'
>>>>>>> origin/main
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
<<<<<<< HEAD
  const [courseEdits, setCourseEdits] = useState<Record<string, CourseDraft>>({})
  const [newCourses, setNewCourses] = useState<Record<string, CourseDraft>>({})
  const [programEdits, setProgramEdits] = useState<Record<string, string>>({})
  const [addingCourseId, setAddingCourseId] = useState<string | null>(null)
=======
  const [feeEdits, setFeeEdits] = useState<Record<string, number>>({})
  const [savingCourseId, setSavingCourseId] = useState<string | null>(null)
>>>>>>> origin/main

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

<<<<<<< HEAD
  const saveCourse = async (course: Course) => {
    const draft = courseEdits[course.id] ?? { name: course.name, fee: course.fee }
    try {
      await api.updateCourse(course.id, draft.name.trim(), draft.fee)
      setCourseEdits((current) => { const next = { ...current }; delete next[course.id]; return next })
      await load()
      message.success('Course আপডেট হয়েছে। আগে ভর্তি হওয়া শিক্ষার্থীদের হিসাব অপরিবর্তিত আছে।')
    } catch (err) { setError(err) }
  }

  const addCourse = async (programId: string) => {
    const draft = newCourses[programId] ?? { name: '', fee: 0 }
    if (!draft.name.trim()) { message.warning('Course-এর নাম লিখুন।'); return }
    try {
      await api.addCourse(programId, draft.name.trim(), draft.fee)
      setNewCourses((current) => ({ ...current, [programId]: { name: '', fee: 0 } }))
      setAddingCourseId(null)
      await load()
      message.success('Program-এ নতুন course যোগ হয়েছে।')
    } catch (err) { setError(err) }
  }

  const programCards = programs.map((program) => (
    <Card key={program.id} className="program-card" size="small">
      <div className="program-card-head">
        <div className="program-card-title">
          <Typography.Title level={5}>{program.name}</Typography.Title>
          <Typography.Text className="muted">{program.courses.length}টি course</Typography.Text>
        </div>
        <Space wrap>
          {programEdits[program.id] !== undefined ? <>
            <Input aria-label="Program-এর নাম" value={programEdits[program.id]} onChange={(e) => setProgramEdits((current) => ({ ...current, [program.id]: e.target.value }))} />
            <Button type="primary" icon={<SaveOutlined />} disabled={!programEdits[program.id].trim()} onClick={async () => { try { await api.updateProgram(program.id, programEdits[program.id].trim()); setProgramEdits((current) => { const next = { ...current }; delete next[program.id]; return next }); await load(); message.success('Program-এর নাম আপডেট হয়েছে।') } catch (err) { setError(err) } }}>সংরক্ষণ</Button>
            <Button icon={<CloseOutlined />} onClick={() => setProgramEdits((current) => { const next = { ...current }; delete next[program.id]; return next })}>বাতিল</Button>
          </> : <>
            <Button icon={<EditOutlined />} onClick={() => setProgramEdits((current) => ({ ...current, [program.id]: program.name }))}>নাম edit</Button>
            <Popconfirm title="এই program মুছবেন?" description="এখানে কোনো শিক্ষার্থী ভর্তি থাকলে মুছতে পারবেন না।" onConfirm={async () => { try { await api.deleteProgram(program.id); await load(); message.success('Program মুছে ফেলা হয়েছে।') } catch (err) { setError(err) } }}><Button danger icon={<DeleteOutlined />}>Program মুছুন</Button></Popconfirm>
          </>}
        </Space>
      </div>
      <div className="course-list">
        {program.courses.map((course) => {
          const editing = courseEdits[course.id]
          return <div className="course-row" key={course.id}>
            {editing ? <div className="course-edit-form">
              <Input aria-label="Course-এর নাম" placeholder="Course-এর নাম" value={editing.name} onChange={(e) => setCourseEdits((current) => ({ ...current, [course.id]: { ...editing, name: e.target.value } }))} />
              <InputNumber aria-label="Course fee" min={0} value={editing.fee} onChange={(v) => setCourseEdits((current) => ({ ...current, [course.id]: { ...editing, fee: v ?? 0 } }))} />
              <Button type="primary" icon={<SaveOutlined />} onClick={() => void saveCourse(course)}>সংরক্ষণ</Button>
              <Button icon={<CloseOutlined />} onClick={() => setCourseEdits((current) => { const next = { ...current }; delete next[course.id]; return next })}>বাতিল</Button>
            </div> : <>
              <div><Typography.Text strong>{course.name}</Typography.Text><Tag color="green">{formatMoney(course.fee)} টাকা</Tag></div>
              <Space size="small"><Button size="small" icon={<EditOutlined />} onClick={() => setCourseEdits((current) => ({ ...current, [course.id]: { name: course.name, fee: course.fee } }))}>Edit</Button><Popconfirm title="Course মুছবেন?" description="এখানে কোনো শিক্ষার্থী ভর্তি থাকলে মুছতে পারবেন না।" onConfirm={async () => { try { await api.deleteCourse(course.id); await load(); message.success('Course মুছে ফেলা হয়েছে।') } catch (err) { setError(err) } }}><Button size="small" danger icon={<DeleteOutlined />}>মুছুন</Button></Popconfirm></Space>
            </>}
          </div>
        })}
      </div>
      {addingCourseId === program.id ? <div className="add-course-form">
        <Typography.Text strong>নতুন course-এর তথ্য</Typography.Text>
        <div className="course-edit-form">
          <Input aria-label="নতুন course-এর নাম" placeholder="Course-এর নাম" value={(newCourses[program.id] ?? { name: '', fee: 0 }).name} onChange={(e) => setNewCourses((current) => ({ ...current, [program.id]: { ...(current[program.id] ?? { name: '', fee: 0 }), name: e.target.value } }))} />
          <InputNumber aria-label="নতুন course fee" min={0} placeholder="Fee (টাকা)" value={(newCourses[program.id] ?? { name: '', fee: 0 }).fee} onChange={(v) => setNewCourses((current) => ({ ...current, [program.id]: { ...(current[program.id] ?? { name: '', fee: 0 }), fee: v ?? 0 } }))} />
          <Button type="primary" icon={<PlusOutlined />} onClick={() => void addCourse(program.id)}>যোগ করুন</Button>
          <Button onClick={() => setAddingCourseId(null)}>বাতিল</Button>
        </div>
      </div> : <Button className="add-course-trigger" icon={<PlusOutlined />} onClick={() => setAddingCourseId(program.id)}>এই program-এ course যোগ করুন</Button>}
    </Card>
  ))
=======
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
>>>>>>> origin/main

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

<<<<<<< HEAD
      <Card title="Program ও course পরিচালনা" extra={<Tag color="blue">{programs.length}টি program</Tag>}>
        <Typography.Paragraph className="muted">প্রতিটি program-এর course আলাদাভাবে যোগ, edit বা মুছুন। ভর্তি থাকা শিক্ষার্থীর পুরোনো হিসাব বদলাবে না।</Typography.Paragraph>
        {programs.length ? <div className="program-card-list">{programCards}</div> : <div className="empty-programs"><Typography.Text className="muted">এখনো কোনো program তৈরি হয়নি। উপরের ফর্মে প্রথম program তৈরি করুন।</Typography.Text></div>}
        <Typography.Paragraph className="muted" style={{ marginTop: 12, marginBottom: 0 }}>
          Fee বা course-এর নাম edit করলে তা নতুন ভর্তির জন্য প্রযোজ্য হবে। আগের শিক্ষার্থীর হিসাব অপরিবর্তিত থাকবে।
=======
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
>>>>>>> origin/main
        </Typography.Paragraph>
      </Card>
    </div>
  )
}
