<template>
  <div class="report-container">
    <el-card class="box-card">
      <template #header>
        <div class="clearfix">
          <span>报表管理</span>
          <el-button type="primary" @click="handleAdd" class="btn-add">
            <el-icon><Plus /></el-icon>
            新增报表
          </el-button>
        </div>
      </template>
      <div class="search-container">
        <el-input v-model="searchForm.name" placeholder="搜索报表" style="width: 200px; margin-right: 10px">
          <template #append>
            <el-button @click="loadReportList"><el-icon><Search /></el-icon></el-button>
          </template>
        </el-input>
      </div>
      <el-table v-loading="loading" :data="reportList" style="width: 100%">
        <el-table-column prop="name" label="报表名称" min-width="120" show-overflow-tooltip />
        <el-table-column prop="dataSourceName" label="数据源" min-width="100" show-overflow-tooltip />
        <el-table-column prop="description" label="描述" min-width="150" show-overflow-tooltip />
        <el-table-column prop="status" label="状态" min-width="80">
          <template #default="scope">
            <el-tag :type="scope.row.status === '正常' ? 'success' : 'danger'">
              {{ scope.row.status }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="menu" label="菜单" min-width="80">
          <template #default="scope">
            <el-tag type="info">{{ scope.row.menu }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="createTime" label="创建时间" min-width="150" show-overflow-tooltip />
        <el-table-column label="操作" min-width="140" fixed="right">
          <template #default="scope">
            <div style="display: flex; gap: 4px; flex-wrap: nowrap;">
              <el-button size="small" circle @click="handleView(scope.row)" type="info" title="查看">
                <el-icon><View /></el-icon>
              </el-button>
              <el-button size="small" circle @click="handleEdit(scope.row)" type="primary" title="编辑">
                <el-icon><Edit /></el-icon>
              </el-button>
              <el-button size="small" circle @click="handleDelete(scope.row)" type="danger" title="删除">
                <el-icon><Delete /></el-icon>
              </el-button>
            </div>
          </template>
        </el-table-column>
      </el-table>
      <div class="pagination-container">
        <el-pagination
          v-model:current-page="queryParams.page"
          v-model:page-size="queryParams.pageSize"
          :page-sizes="[10, 20, 50, 100]"
          layout="total, sizes, prev, pager, next, jumper"
          :total="total"
          @size-change="handleSizeChange"
          @current-change="handleCurrentChange"
        />
      </div>
    </el-card>

    <!-- 新增/编辑对话框 -->
    <el-dialog
      v-model="dialogVisible"
      :title="dialogType === 'add' ? '新增报表' : '编辑报表'"
      width="800px"
    >
      <el-form :model="formData" :rules="rules" ref="formRef" label-width="100px">
        <el-form-item label="报表名称" prop="name">
          <el-input v-model="formData.name" placeholder="请输入报表名称" />
        </el-form-item>
        <el-form-item label="数据源" prop="dataSourceId">
          <el-select v-model="formData.dataSourceId" placeholder="请选择数据源" @change="handleDataSourceChange">
            <el-option
              v-for="item in dataSourceList"
              :key="item.id"
              :label="item.name"
              :value="item.id"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="描述">
          <el-input
            v-model="formData.description"
            type="textarea"
            :rows="2"
            placeholder="请输入描述"
          />
        </el-form-item>
        <el-form-item label="报表SQL" prop="sql">
          <el-input
            v-model="formData.sql"
            type="textarea"
            :rows="5"
            placeholder="请输入报表SQL"
          />
        </el-form-item>
        <el-form-item label="状态" prop="status">
          <el-select v-model="formData.status" placeholder="请选择状态">
            <el-option label="正常" value="正常" />
            <el-option label="异常" value="异常" />
          </el-select>
        </el-form-item>
        <el-form-item label="菜单">
          <el-select v-model="formData.menu" placeholder="请选择菜单">
            <el-option label="已生成" value="已生成" />
            <el-option label="未生成" value="未生成" />
          </el-select>
        </el-form-item>
      </el-form>
      <template #footer>
        <span class="dialog-footer">
          <el-button @click="dialogVisible = false">取消</el-button>
          <el-button type="primary" @click="handleSubmit" :loading="submitLoading">
            确定
          </el-button>
        </span>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, onMounted } from 'vue';
import { ElMessage, ElMessageBox } from 'element-plus';
import { Plus, Edit, Delete, View, Search } from '@element-plus/icons-vue';
import { getAPI } from '/@/utils/axios-utils';
import { ReportApi } from '/@/api-services/apis/sys-report-api';
import { DataSourceApi } from '/@/api-services/apis/sys-data-source-api';

// 表格数据
const reportList = ref<any[]>([]);
const loading = ref(false);
const total = ref(0);

// 搜索表单
const searchForm = reactive({
  name: ''
});

// 分页参数
const queryParams = reactive({
  page: 1,
  pageSize: 10,
  name: ''
});

// 数据源列表
const dataSourceList = ref<any[]>([]);

// 对话框
const dialogVisible = ref(false);
const dialogType = ref('add');
const formRef = ref();
const submitLoading = ref(false);

// 表单数据
const formData = reactive({
  id: '',
  name: '',
  dataSourceId: '',
  dataSourceName: '',
  description: '',
  sql: '',
  fieldConfig: '',
  paramConfig: '',
  status: '正常',
  menu: '未生成'
});

// 表单验证规则
const rules = reactive({
  name: [{ required: true, message: '请输入报表名称', trigger: 'blur' }],
  dataSourceId: [{ required: true, message: '请选择数据源', trigger: 'change' }],
  sql: [{ required: true, message: '请输入报表SQL', trigger: 'blur' }],
  status: [{ required: true, message: '请选择状态', trigger: 'change' }]
});

// 加载报表列表
const loadReportList = async () => {
  loading.value = true;
  try {
    queryParams.name = searchForm.name;
    const res = await getAPI(ReportApi).apiSysReportPagePost(queryParams);
    reportList.value = res.data.result?.items ?? [];
    total.value = res.data.result?.total ?? 0;
  } catch (error) {
    ElMessage.error('获取报表列表失败');
  } finally {
    loading.value = false;
  }
};

// 加载数据源列表
const loadDataSourceList = async () => {
  try {
    const res = await getAPI(DataSourceApi).apiSysDataSourcePagePost({ page: 1, pageSize: 100 });
    dataSourceList.value = res.data.result?.items ?? [];
  } catch (error) {
    ElMessage.error('获取数据源列表失败');
  }
};

// 分页
const handleSizeChange = (size: number) => {
  queryParams.pageSize = size;
  loadReportList();
};

const handleCurrentChange = (current: number) => {
  queryParams.page = current;
  loadReportList();
};

// 新增
const handleAdd = () => {
  dialogType.value = 'add';
  Object.assign(formData, {
    id: '',
    name: '',
    dataSourceId: '',
    dataSourceName: '',
    description: '',
    sql: '',
    fieldConfig: '',
    paramConfig: '',
    status: '正常',
    menu: '未生成'
  });
  dialogVisible.value = true;
};

// 编辑
const handleEdit = (row: any) => {
  dialogType.value = 'edit';
  Object.assign(formData, row);
  dialogVisible.value = true;
};

// 查看
const handleView = (row: any) => {
  // 跳转到报表设计页面
  router.push(`/report/design?id=${row.id}`);
};

// 删除
const handleDelete = (row: any) => {
  ElMessageBox.confirm(
    `确定要删除报表「${row.name}」吗？`,
    '警告',
    {
      confirmButtonText: '确定',
      cancelButtonText: '取消',
      type: 'warning'
    }
  ).then(async () => {
    try {
      await getAPI(ReportApi).apiSysReportDeleteDelete({ id: row.id });
      ElMessage.success('删除成功');
      loadReportList();
    } catch (error) {
      ElMessage.error('删除失败');
    }
  }).catch(() => {
    // 取消删除
  });
};

// 数据源变化事件
const handleDataSourceChange = (dataSourceId: number) => {
  const dataSource = dataSourceList.value.find(item => item.id === dataSourceId);
  if (dataSource) {
    formData.dataSourceName = dataSource.name;
  }
};

// 提交表单
const handleSubmit = async () => {
  if (!formRef.value) return;
  
  await formRef.value.validate(async (valid: boolean) => {
    if (valid) {
      submitLoading.value = true;
      
      try {
        if (dialogType.value === 'add') {
          // 新增
          await getAPI(ReportApi).apiSysReportAddPost(formData);
          ElMessage.success('新增成功');
        } else {
          // 编辑
          await getAPI(ReportApi).apiSysReportUpdatePut(formData);
          ElMessage.success('编辑成功');
        }
        
        dialogVisible.value = false;
        loadReportList();
      } catch (error) {
        ElMessage.error('操作失败');
      } finally {
        submitLoading.value = false;
      }
    }
  });
};

// 初始化
onMounted(() => {
  loadReportList();
  loadDataSourceList();
});
</script>

<style scoped>
.report-container {
  padding: 20px;
}

.box-card {
  margin-bottom: 20px;
}

.clearfix {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.btn-add {
  margin-top: 0;
}

.search-container {
  margin-bottom: 20px;
}

.pagination-container {
  margin-top: 20px;
  display: flex;
  justify-content: flex-end;
}
</style>
